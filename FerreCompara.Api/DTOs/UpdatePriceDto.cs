namespace FerreCompara.Api.DTOs
{
    public class UpdatePriceDto
    {
        public int InventoryId { get; set; }
        public decimal NewPrice { get; set; }
    }
}
