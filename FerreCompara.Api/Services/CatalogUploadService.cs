using System.Globalization;
using System.Text;
using System.Text.Json;
using FerreCompara.Api.DTOs;
using FerreCompara.Api.Models;
using Newtonsoft.Json.Linq;
using Supabase;

namespace FerreCompara.Api.Services
{
    public interface ICatalogUploadService
    {
        Task<UploadResultDto> ProcessUploadAsync(IFormFile file, int tiendaId);
        Task<PreviewResultDto> PreviewUploadAsync(Guid uploadId, int tiendaId);
        Task<CommitResultDto> CommitUploadAsync(Guid uploadId, string strategy, int tiendaId);
        Task DeleteRowAsync(Guid uploadId, int rowNumber, int tiendaId);
        Task<CatalogUploadRowModel> UpdateRowAsync(Guid uploadId, int rowNumber, UpdateRowDto dto, int tiendaId);
    }

    public class CatalogUploadService : ICatalogUploadService
    {
        private readonly Client _supabaseClient;
        private readonly IExcelParserService _parser;
        private readonly IColumnMapperService _mapper;

        private static readonly HashSet<string> AllowedExtensions =
            new(StringComparer.OrdinalIgnoreCase) { ".xlsx", ".csv" };
        private const long MaxFileSizeBytes = 10 * 1024 * 1024;

        public CatalogUploadService(Client supabaseClient, IExcelParserService parser, IColumnMapperService mapper)
        {
            _supabaseClient = supabaseClient;
            _parser = parser;
            _mapper = mapper;
        }

        public async Task<UploadResultDto> ProcessUploadAsync(IFormFile file, int tiendaId)
        {
            ValidateFile(file);

            var parsed = await _parser.ParseAsync(file);

            if (parsed.Rows.Count < 1)
                throw new InvalidOperationException("El archivo debe contener al menos una fila de datos además de los encabezados.");

            var mapping = _mapper.DetectMapping(parsed.Headers);
            var requiresConfirmation = _mapper.RequiresConfirmation(mapping);

            var upload = new CatalogUploadModel
            {
                TiendaId = tiendaId,
                Filename = file.FileName,
                Status = "mapped",
                ColumnMapping = JsonSerializer.Serialize(mapping),
                TotalRows = parsed.Rows.Count,
                CreatedAt = DateTime.UtcNow
            };

            var uploadResponse = await _supabaseClient.From<CatalogUploadModel>().Insert(upload);
            var savedUpload = uploadResponse.Models.FirstOrDefault()
                ?? throw new InvalidOperationException("Error al guardar el upload en la base de datos.");

            var rowModels = parsed.Rows.Select((row, index) =>
            {
                var rawDict = new Dictionary<string, string>();
                for (int i = 0; i < parsed.Headers.Count && i < row.Count; i++)
                    rawDict[parsed.Headers[i]] = row[i];

                return new CatalogUploadRowModel
                {
                    UploadId = savedUpload.Id,
                    RowNumber = index + 1,
                    RawData = JsonSerializer.Serialize(rawDict),
                    Status = "pending"
                };
            }).ToList();

            await _supabaseClient.From<CatalogUploadRowModel>().Insert(rowModels);

            return new UploadResultDto
            {
                UploadId = savedUpload.Id,
                DetectedHeaders = parsed.Headers,
                SuggestedMapping = mapping,
                RowCount = parsed.Rows.Count,
                RequiresMappingConfirmation = requiresConfirmation
            };
        }

        public async Task<PreviewResultDto> PreviewUploadAsync(Guid uploadId, int tiendaId)
        {
            // 1. Buscar upload y validar propiedad
            var uploadResp = await _supabaseClient
                .From<CatalogUploadModel>()
                .Filter("id", Postgrest.Constants.Operator.Equals, uploadId.ToString())
                .Get();
            var upload = uploadResp.Models.FirstOrDefault();

            if (upload == null || upload.TiendaId != tiendaId)
                throw new KeyNotFoundException("Upload no encontrado o no pertenece a esta tienda.");

            if (upload.Status != "mapped" && upload.Status != "previewed")
                throw new InvalidOperationException("El upload no está en estado válido para preview.");

            // 2. Cargar filas y mapping
            var rowsResp = await _supabaseClient
                .From<CatalogUploadRowModel>()
                .Filter("upload_id", Postgrest.Constants.Operator.Equals, uploadId.ToString())
                .Get();
            var rows = rowsResp.Models;

            var mapping = JsonSerializer.Deserialize<Dictionary<string, string>>(upload.ColumnMapping ?? "{}")
                ?? new Dictionary<string, string>();

            // 3. Cargar productos y construir lookup por nombre normalizado
            var productosResp = await _supabaseClient.From<ProductModel>().Get();
            var productosPorNombre = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in productosResp.Models)
            {
                var key = !string.IsNullOrWhiteSpace(p.NormalizedName)
                    ? p.NormalizedName
                    : Normalize(p.Nombre);
                if (!string.IsNullOrEmpty(key) && !productosPorNombre.ContainsKey(key))
                    productosPorNombre[key] = p.Id;
            }

            // 4. Cargar inventario de la tienda
            var invResp = await _supabaseClient
                .From<InventoryModel>()
                .Filter("tienda_id", Postgrest.Constants.Operator.Equals, tiendaId.ToString())
                .Get();
            var productosEnInventario = invResp.Models.Select(i => i.ProductoId).ToHashSet();

            // 5. Procesar cada fila
            var result = new PreviewResultDto { UploadId = uploadId };

            mapping.TryGetValue("sku",      out var skuCol);
            mapping.TryGetValue("nombre",   out var nombreCol);
            mapping.TryGetValue("precio",   out var precioCol);
            mapping.TryGetValue("stock",    out var stockCol);
            mapping.TryGetValue("categoria", out var categoriaCol);

            foreach (var row in rows)
            {
                var rawData = JsonSerializer.Deserialize<Dictionary<string, string>>(row.RawData ?? "{}")
                    ?? new Dictionary<string, string>();

                var sku      = skuCol      != null && rawData.TryGetValue(skuCol,      out var sv) ? sv : null;
                var nombre   = nombreCol   != null && rawData.TryGetValue(nombreCol,   out var nv) ? nv : null;
                var precioStr = precioCol  != null && rawData.TryGetValue(precioCol,   out var pv) ? pv : null;
                var stockStr  = stockCol   != null && rawData.TryGetValue(stockCol,    out var tv) ? tv : null;
                var categoria = categoriaCol != null && rawData.TryGetValue(categoriaCol, out var cv) ? cv : null;

                var precio = ParsePrecio(precioStr);
                int? stock = int.TryParse(stockStr, out var sp) ? sp : null;

                string? errorMessage = null;
                if (string.IsNullOrWhiteSpace(nombre))
                    errorMessage = "Nombre vacío";
                else if (precio == null || precio <= 0)
                    errorMessage = "Precio inválido";
                else if (stock == null || stock < 0)
                    errorMessage = "Stock inválido";

                string rowStatus;
                var parsedRow = new ParsedRow
                {
                    Sku      = sku,
                    Nombre   = nombre,
                    Precio   = precio,
                    Stock    = stock,
                    Categoria = categoria
                };

                if (errorMessage != null)
                {
                    rowStatus = "error";
                    result.Errores.Add(new PreviewRowErrorDto
                    {
                        RowNumber = row.RowNumber,
                        Motivo    = errorMessage,
                        RawData   = rawData
                    });
                }
                else
                {
                    var nombreNorm = Normalize(nombre!);
                    if (productosPorNombre.TryGetValue(nombreNorm, out var productoId))
                    {
                        parsedRow.Tipo               = "existente";
                        parsedRow.ProductoIdExistente = productoId;
                        parsedRow.YaEnInventario      = productosEnInventario.Contains(productoId);
                        rowStatus = "valid";
                        result.Existentes.Add(new PreviewRowExistenteDto
                        {
                            RowNumber           = row.RowNumber,
                            Nombre              = nombre!,
                            ProductoIdExistente = productoId,
                            YaEnInventario      = parsedRow.YaEnInventario,
                            PrecioNuevo         = precio!.Value,
                            StockNuevo          = stock!.Value
                        });
                    }
                    else
                    {
                        parsedRow.Tipo = "nuevo";
                        rowStatus = "valid";
                        result.Nuevos.Add(new PreviewRowNuevoDto
                        {
                            RowNumber = row.RowNumber,
                            Sku       = sku ?? string.Empty,
                            Nombre    = nombre!,
                            Precio    = precio!.Value,
                            Stock     = stock!.Value,
                            Categoria = categoria ?? string.Empty
                        });
                    }
                }

                // Actualizar la fila en BD
                var parsedDict = JObject.FromObject(parsedRow);

                var updateReq = _supabaseClient
                    .From<CatalogUploadRowModel>()
                    .Filter("id", Postgrest.Constants.Operator.Equals, row.Id.ToString())
                    .Set(r => r.ParsedData!, parsedDict)
                    .Set(r => r.Status, rowStatus);

                if (errorMessage != null)
                    updateReq = updateReq.Set(r => r.ErrorMessage!, errorMessage);

                await updateReq.Update();
            }

            // 6. Actualizar status del upload
            await _supabaseClient
                .From<CatalogUploadModel>()
                .Filter("id", Postgrest.Constants.Operator.Equals, uploadId.ToString())
                .Set(u => u.Status, "previewed")
                .Update();

            // 7. Construir resultado
            result.TotalRows = rows.Count;
            result.Resumen = new PreviewResumenDto
            {
                NuevosCount     = result.Nuevos.Count,
                ExistentesCount = result.Existentes.Count,
                ErroresCount    = result.Errores.Count
            };

            return result;
        }

        public async Task<CommitResultDto> CommitUploadAsync(Guid uploadId, string strategy, int tiendaId)
        {
            if (strategy != "ReplaceAll" && strategy != "AppendOnly" && strategy != "UpdateExisting")
                throw new ArgumentException("Estrategia inválida. Valores permitidos: ReplaceAll, AppendOnly, UpdateExisting.");

            var uploadResp = await _supabaseClient
                .From<CatalogUploadModel>()
                .Filter("id", Postgrest.Constants.Operator.Equals, uploadId.ToString())
                .Get();
            var upload = uploadResp.Models.FirstOrDefault();

            if (upload == null)
                throw new KeyNotFoundException("Upload no encontrado.");
            if (upload.TiendaId != tiendaId)
                throw new UnauthorizedAccessException("El upload no pertenece a esta tienda.");
            if (upload.Status != "previewed")
                throw new InvalidOperationException("El upload debe estar en estado 'previewed' para hacer commit.");

            var rpcResponse = await _supabaseClient.Rpc("commit_catalog_upload", new
            {
                p_upload_id = uploadId,
                p_strategy = strategy,
                p_tienda_id = tiendaId
            });

            var json = rpcResponse.Content ?? "{}";
            return Newtonsoft.Json.JsonConvert.DeserializeObject<CommitResultDto>(json) ?? new CommitResultDto();
        }

        private static void ValidateFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("El archivo está vacío o no fue proporcionado.");

            if (file.Length > MaxFileSizeBytes)
                throw new ArgumentException("El archivo supera el límite de 10MB.");

            var extension = Path.GetExtension(file.FileName);
            if (!AllowedExtensions.Contains(extension))
                throw new ArgumentException("Formato no soportado. Use .xlsx o .csv.");
        }

        private static decimal? ParsePrecio(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var d))
                return d;
            var normalizado = value.Replace(',', '.');
            if (decimal.TryParse(normalizado, NumberStyles.Any, CultureInfo.InvariantCulture, out d))
                return d;
            return null;
        }

        private static string Normalize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var nfd = text.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var c in nfd)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant().Trim();
        }

        private class ParsedRow
        {
            public string? Sku { get; set; }
            public string? Nombre { get; set; }
            public decimal? Precio { get; set; }
            public int? Stock { get; set; }
            public string? Categoria { get; set; }
            public string Tipo { get; set; } = string.Empty;
            public int? ProductoIdExistente { get; set; }
            public bool YaEnInventario { get; set; }
        }

        // ──────────────────────────────────────────────────────────────────────
        // DELETE ROW
        // ──────────────────────────────────────────────────────────────────────
        public async Task DeleteRowAsync(Guid uploadId, int rowNumber, int tiendaId)
        {
            var upload = await GetUploadOrThrowAsync(uploadId, tiendaId);

            if (upload.Status == "committed")
                throw new InvalidOperationException("No se puede modificar una carga ya aplicada.");

            var rowsResp = await _supabaseClient
                .From<CatalogUploadRowModel>()
                .Filter("upload_id", Postgrest.Constants.Operator.Equals, uploadId.ToString())
                .Filter("row_number", Postgrest.Constants.Operator.Equals, rowNumber.ToString())
                .Get();

            var row = rowsResp.Models.FirstOrDefault();
            if (row == null)
                throw new KeyNotFoundException($"Fila {rowNumber} no encontrada en el upload.");

            await _supabaseClient
                .From<CatalogUploadRowModel>()
                .Filter("upload_id", Postgrest.Constants.Operator.Equals, uploadId.ToString())
                .Filter("row_number", Postgrest.Constants.Operator.Equals, rowNumber.ToString())
                .Delete();
        }

        // ──────────────────────────────────────────────────────────────────────
        // UPDATE ROW
        // ──────────────────────────────────────────────────────────────────────
        public async Task<CatalogUploadRowModel> UpdateRowAsync(Guid uploadId, int rowNumber, UpdateRowDto dto, int tiendaId)
        {
            var upload = await GetUploadOrThrowAsync(uploadId, tiendaId);

            if (upload.Status == "committed")
                throw new InvalidOperationException("No se puede modificar una carga ya aplicada.");

            var rowsResp = await _supabaseClient
                .From<CatalogUploadRowModel>()
                .Filter("upload_id", Postgrest.Constants.Operator.Equals, uploadId.ToString())
                .Filter("row_number", Postgrest.Constants.Operator.Equals, rowNumber.ToString())
                .Get();

            var row = rowsResp.Models.FirstOrDefault();
            if (row == null)
                throw new KeyNotFoundException($"Fila {rowNumber} no encontrada en el upload.");

            // Deserializar parsed_data actual
            var parsedDict = new Dictionary<string, object>();
            if (row.ParsedData != null)
            {
                foreach (var prop in row.ParsedData.Properties())
                {
                    parsedDict[prop.Name] = prop.Value;
                }
            }

            // Actualizar solo los campos no-null del DTO
            if (dto.Nombre != null)   parsedDict["Nombre"]   = dto.Nombre;
            if (dto.Precio != null)   parsedDict["Precio"]   = dto.Precio;
            if (dto.Stock != null)    parsedDict["Stock"]     = dto.Stock;
            if (dto.Categoria != null) parsedDict["Categoria"] = dto.Categoria;

            row.ParsedData = JObject.FromObject(parsedDict);
            row.Status = "valid";

            await _supabaseClient
                .From<CatalogUploadRowModel>()
                .Filter("upload_id", Postgrest.Constants.Operator.Equals, uploadId.ToString())
                .Filter("row_number", Postgrest.Constants.Operator.Equals, rowNumber.ToString())
                .Set(r => r.ParsedData, row.ParsedData!)
                .Set(r => r.Status, "valid")
                .Update();

            // Resetear upload a 'mapped' para permitir nuevo preview
            await _supabaseClient
                .From<CatalogUploadModel>()
                .Filter("id", Postgrest.Constants.Operator.Equals, uploadId.ToString())
                .Set(u => u.Status, "mapped")
                .Update();

            return row;
        }

        // ──────────────────────────────────────────────────────────────────────
        // HELPER PRIVADO
        // ──────────────────────────────────────────────────────────────────────
        private async Task<CatalogUploadModel> GetUploadOrThrowAsync(Guid uploadId, int tiendaId)
        {
            var uploadResp = await _supabaseClient
                .From<CatalogUploadModel>()
                .Filter("id", Postgrest.Constants.Operator.Equals, uploadId.ToString())
                .Get();

            var upload = uploadResp.Models.FirstOrDefault();
            if (upload == null || upload.TiendaId != tiendaId)
                throw new KeyNotFoundException("Upload no encontrado o no pertenece a esta tienda.");

            return upload;
        }

    }
}
