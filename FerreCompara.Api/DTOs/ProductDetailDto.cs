namespace FerreCompara.Api.DTOs
{
    public class ProductDetailDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public List<StorePriceDto> Prices { get; set; } = new();
    }

    public class StorePriceDto
    {
        public int StoreId { get; set; }
        public string StoreName { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }
}
