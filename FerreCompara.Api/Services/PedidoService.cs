using FerreCompara.Api.DTOs;
using FerreCompara.Api.Models;
using Supabase;

namespace FerreCompara.Api.Services
{
    public interface IPedidoService
    {
        Task<PedidoResponseDto> CrearPedidoAsync(string clienteId, CrearPedidoDto dto);
        Task<List<PedidoListItemDto>> GetPedidosClienteAsync(string clienteId);
        Task<List<PedidoListItemDto>> GetPedidosTiendaAsync(int tiendaId);
        Task<bool> ActualizarEstadoAsync(long pedidoId, int tiendaId, string nuevoEstado);
    }

    public class PedidoService : IPedidoService
    {
        private readonly Client _supabase;
        private const decimal IVA_RATE = 0.15m;

        public PedidoService(Client supabase)
        {
            _supabase = supabase;
        }

        // ──────────────────────────────────────────────────────────────────────
        // CREAR PEDIDO
        // ──────────────────────────────────────────────────────────────────────
        public async Task<PedidoResponseDto> CrearPedidoAsync(string clienteId, CrearPedidoDto dto)
        {
            if (!dto.Items.Any())
                throw new ArgumentException("El pedido debe tener al menos un producto.");

            // Calcular totales
            decimal subtotal = dto.Items.Sum(i => i.PrecioUnitario * (1 - i.DescuentoPct / 100) * i.Cantidad);
            decimal descuento = dto.Items.Sum(i => i.PrecioUnitario * (i.DescuentoPct / 100) * i.Cantidad);
            decimal iva = subtotal * IVA_RATE;
            decimal total = subtotal + iva;

            // 1. Insertar cabecera del pedido
            var pedidoModel = new PedidoModel
            {
                ClienteId   = clienteId,
                TiendaId    = dto.TiendaId,
                Estado      = "pendiente",
                TipoVenta   = dto.TipoVenta,
                EsMayorista = dto.EsMayorista,
                Subtotal    = Math.Round(subtotal, 2),
                Descuento   = Math.Round(descuento, 2),
                Iva         = Math.Round(iva, 2),
                Total       = Math.Round(total, 2),
                Notas       = dto.Notas ?? ""
            };

            var pedidoResp = await _supabase
                .From<PedidoModel>()
                .Insert(pedidoModel);

            var pedidoCreado = pedidoResp.Models.FirstOrDefault()
                ?? throw new Exception("No se pudo crear el pedido en la base de datos.");

            long pedidoId = pedidoCreado.Id;

            // 2. Insertar items del pedido
            var itemModels = dto.Items.Select(i => new PedidoItemModel
            {
                PedidoId       = pedidoId,
                ProductoId     = i.ProductoId,
                NombreProducto = i.NombreProducto,
                Sku            = i.Sku,
                Cantidad       = i.Cantidad,
                PrecioUnitario = Math.Round(i.PrecioUnitario, 2),
                DescuentoPct   = Math.Round(i.DescuentoPct, 2),
                Total          = Math.Round(i.PrecioUnitario * (1 - i.DescuentoPct / 100) * i.Cantidad, 2)
            }).ToList();

            await _supabase.From<PedidoItemModel>().Insert(itemModels);

            return new PedidoResponseDto
            {
                PedidoId  = pedidoId,
                Estado    = "pendiente",
                Subtotal  = Math.Round(subtotal, 2),
                Descuento = Math.Round(descuento, 2),
                Iva       = Math.Round(iva, 2),
                Total     = Math.Round(total, 2),
                CreadoEn  = DateTime.UtcNow,
                Mensaje   = "Pedido creado exitosamente. La tienda fue notificada."
            };
        }

        // ──────────────────────────────────────────────────────────────────────
        // PEDIDOS DEL CLIENTE (historial)
        // ──────────────────────────────────────────────────────────────────────
        public async Task<List<PedidoListItemDto>> GetPedidosClienteAsync(string clienteId)
        {
            var resp = await _supabase
                .From<PedidoModel>()
                .Select("*, pedido_items(*)")
                .Filter("cliente_id", Postgrest.Constants.Operator.Equals, clienteId)
                .Order("created_at", Postgrest.Constants.Ordering.Descending)
                .Get();

            return ParsePedidos(resp.Content);
        }

        // ──────────────────────────────────────────────────────────────────────
        // PEDIDOS RECIBIDOS POR LA TIENDA
        // ──────────────────────────────────────────────────────────────────────
        public async Task<List<PedidoListItemDto>> GetPedidosTiendaAsync(int tiendaId)
        {
            var resp = await _supabase
                .From<PedidoModel>()
                .Select("*, pedido_items(*), profiles(nombre_completo)")
                .Filter("tienda_id", Postgrest.Constants.Operator.Equals, tiendaId.ToString())
                .Order("created_at", Postgrest.Constants.Ordering.Descending)
                .Get();

            return ParsePedidos(resp.Content);
        }

        // ──────────────────────────────────────────────────────────────────────
        // ACTUALIZAR ESTADO DEL PEDIDO (solo la tienda puede hacerlo)
        // ──────────────────────────────────────────────────────────────────────
        public async Task<bool> ActualizarEstadoAsync(long pedidoId, int tiendaId, string nuevoEstado)
        {
            var estadosValidos = new[] { "pendiente", "confirmado", "en_proceso", "entregado", "cancelado" };
            if (!estadosValidos.Contains(nuevoEstado))
                throw new ArgumentException("Estado no válido: " + nuevoEstado);

            await _supabase
                .From<PedidoModel>()
                .Filter("id", Postgrest.Constants.Operator.Equals, pedidoId.ToString())
                .Filter("tienda_id", Postgrest.Constants.Operator.Equals, tiendaId.ToString())
                .Set(p => p.Estado, nuevoEstado)
                .Update();

            return true;
        }

        // ──────────────────────────────────────────────────────────────────────
        // HELPERS
        // ──────────────────────────────────────────────────────────────────────
        private static List<PedidoListItemDto> ParsePedidos(string? json)
        {
            var result = new List<PedidoListItemDto>();
            if (string.IsNullOrEmpty(json)) return result;

            using var doc = System.Text.Json.JsonDocument.Parse(json);
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                var items = new List<PedidoItemDetalleDto>();
                if (el.TryGetProperty("pedido_items", out var itemsEl))
                {
                    foreach (var it in itemsEl.EnumerateArray())
                    {
                        items.Add(new PedidoItemDetalleDto
                        {
                            NombreProducto = it.TryGetProperty("nombre_producto", out var n) ? n.GetString() ?? "" : "",
                            Sku            = it.TryGetProperty("sku", out var s) ? s.GetString() ?? "" : "",
                            Cantidad       = it.TryGetProperty("cantidad", out var c) ? c.GetInt32() : 0,
                            PrecioUnitario = it.TryGetProperty("precio_unitario", out var p) ? p.GetDecimal() : 0,
                            DescuentoPct   = it.TryGetProperty("descuento_pct", out var d) ? d.GetDecimal() : 0,
                            Total          = it.TryGetProperty("total", out var t) ? t.GetDecimal() : 0,
                        });
                    }
                }

                string? nombreCliente = null;
                if (el.TryGetProperty("profiles", out var prof) && prof.ValueKind == System.Text.Json.JsonValueKind.Object)
                    prof.TryGetProperty("nombre_completo", out var nc);

                result.Add(new PedidoListItemDto
                {
                    Id            = el.TryGetProperty("id", out var id) ? id.GetInt64() : 0,
                    Estado        = el.TryGetProperty("estado", out var est) ? est.GetString() ?? "" : "",
                    TipoVenta     = el.TryGetProperty("tipo_venta", out var tv) ? tv.GetString() ?? "" : "",
                    EsMayorista   = el.TryGetProperty("es_mayorista", out var em) && em.GetBoolean(),
                    Total         = el.TryGetProperty("total", out var tot) ? tot.GetDecimal() : 0,
                    CantidadItems = items.Count,
                    CreadoEn      = el.TryGetProperty("created_at", out var ca) ? ca.GetDateTime() : DateTime.UtcNow,
                    NombreCliente = nombreCliente,
                    Items         = items
                });
            }

            return result;
        }
    }
}
