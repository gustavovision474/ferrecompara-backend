namespace FerreCompara.Api.DTOs
{
    public class UpdateRowDto
    {
        public string? Nombre { get; set; }
        public decimal? Precio { get; set; }
        public int? Stock { get; set; }
        public string? Categoria { get; set; }
    }
}
