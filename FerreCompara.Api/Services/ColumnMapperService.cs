namespace FerreCompara.Api.Services
{
    public interface IColumnMapperService
    {
        Dictionary<string, string> DetectMapping(List<string> headers);
        bool RequiresConfirmation(Dictionary<string, string> mapping);
    }

    public class ColumnMapperService : IColumnMapperService
    {
        private static readonly Dictionary<string, string[]> FieldKeywords = new()
        {
            ["sku"]      = ["codigo", "código", "sku", "ref", "referencia", "item", "id"],
            ["nombre"]   = ["nombre", "descripcion", "descripción", "producto", "articulo", "artículo"],
            ["precio"]   = ["precio", "p.unit", "punit", "valor", "costo", "$"],
            ["stock"]    = ["stock", "cantidad", "cant", "existencia", "inventario", "disponible"],
            ["categoria"] = ["categoria", "categoría", "tipo", "rubro", "linea", "línea"]
        };

        public Dictionary<string, string> DetectMapping(List<string> headers)
        {
            var mapping = new Dictionary<string, string>();

            foreach (var (field, keywords) in FieldKeywords)
            {
                foreach (var header in headers)
                {
                    var normalized = NormalizeText(header);
                    if (keywords.Any(k => normalized.Contains(NormalizeText(k))))
                    {
                        mapping[field] = header;
                        break;
                    }
                }
            }

            return mapping;
        }

        public bool RequiresConfirmation(Dictionary<string, string> mapping) =>
            !mapping.ContainsKey("nombre") || !mapping.ContainsKey("precio");

        private static string NormalizeText(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var normalized = text.Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder();
            foreach (var c in normalized)
            {
                var unicodeCategory = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
                if (unicodeCategory != System.Globalization.UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(System.Text.NormalizationForm.FormC).ToLowerInvariant();
        }
    }
}
