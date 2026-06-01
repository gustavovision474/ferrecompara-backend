namespace FerreCompara.Api.DTOs
{
    public class SyncProductsDto
    {
        public int StoreId { get; set; }
        public List<ProductImportDto> Items { get; set; } = new();
    }

    public class ProductImportDto
    {
        public string Sku { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }
}
