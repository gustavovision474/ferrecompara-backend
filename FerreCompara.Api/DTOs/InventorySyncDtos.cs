namespace FerreCompara.Api.DTOs
{
    public class SyncItemDto
    {
        public string ProductName { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public bool Offer { get; set; }
    }

    public class UpdateInventoryItemDto
    {
        public decimal? Price { get; set; }
        public int? Stock { get; set; }
        public bool? Offer { get; set; }
    }
}
