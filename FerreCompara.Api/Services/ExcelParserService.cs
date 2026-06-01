using ClosedXML.Excel;

namespace FerreCompara.Api.Services
{
    public class ParsedFile
    {
        public List<string> Headers { get; set; } = new();
        public List<List<string>> Rows { get; set; } = new();
    }

    public interface IExcelParserService
    {
        Task<ParsedFile> ParseAsync(IFormFile file);
    }

    public class ExcelParserService : IExcelParserService
    {
        public async Task<ParsedFile> ParseAsync(IFormFile file)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            return extension switch
            {
                ".xlsx" => await ParseXlsxAsync(file),
                ".csv"  => await ParseCsvAsync(file),
                _       => throw new InvalidOperationException($"Formato no soportado: {extension}")
            };
        }

        private static async Task<ParsedFile> ParseXlsxAsync(IFormFile file)
        {
            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;

            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheets.First();

            var lastCol = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;
            var allRows = new List<List<string>>();

            foreach (var row in sheet.RowsUsed())
            {
                var cells = Enumerable.Range(1, lastCol)
                    .Select(col => row.Cell(col).GetString().Trim())
                    .ToList();
                allRows.Add(cells);
            }

            return ExtractHeadersAndRows(allRows);
        }

        private static async Task<ParsedFile> ParseCsvAsync(IFormFile file)
        {
            using var reader = new StreamReader(file.OpenReadStream(), System.Text.Encoding.UTF8);
            using var csv = new CsvHelper.CsvReader(reader, new CsvHelper.Configuration.CsvConfiguration(System.Globalization.CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = false,
                IgnoreBlankLines = true
            });

            var allRows = new List<List<string>>();
            while (await csv.ReadAsync())
            {
                var row = new List<string>();
                for (int i = 0; csv.TryGetField<string>(i, out var value); i++)
                    row.Add(value?.Trim() ?? string.Empty);
                if (row.Any(c => !string.IsNullOrWhiteSpace(c)))
                    allRows.Add(row);
            }

            return ExtractHeadersAndRows(allRows);
        }

        private static ParsedFile ExtractHeadersAndRows(List<List<string>> allRows)
        {
            int headerIndex = -1;

            for (int i = 0; i < allRows.Count; i++)
            {
                var nonEmpty = allRows[i].Where(c => !string.IsNullOrWhiteSpace(c)).ToList();
                // Fila de encabezado: >= 2 celdas no vacías, ninguna puramente numérica
                if (nonEmpty.Count >= 2 && nonEmpty.All(c => !decimal.TryParse(c, out _)))
                {
                    headerIndex = i;
                    break;
                }
            }

            if (headerIndex < 0)
                throw new InvalidOperationException("No se encontró una fila de encabezados válida en el archivo.");

            var dataRows = allRows
                .Skip(headerIndex + 1)
                .Where(r => r.Any(c => !string.IsNullOrWhiteSpace(c)))
                .ToList();

            return new ParsedFile
            {
                Headers = allRows[headerIndex],
                Rows = dataRows
            };
        }
    }
}
