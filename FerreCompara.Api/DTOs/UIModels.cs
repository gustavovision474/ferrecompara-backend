namespace FerreCompara.Api.DTOs
{
    public class TiendaUI
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public double Rating { get; set; }
        public int Reviews { get; set; }
        public string Image { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Distance { get; set; } = string.Empty;
        public List<string> Categories { get; set; } = new();
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public string? Direccion { get; set; }
    }

    public class ProductUI
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public decimal MinPrice { get; set; }
        public decimal MaxPrice { get; set; }
        public string Image { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? Tag { get; set; }
        public string Category { get; set; } = string.Empty;
        public int Stock { get; set; }
    }
}
