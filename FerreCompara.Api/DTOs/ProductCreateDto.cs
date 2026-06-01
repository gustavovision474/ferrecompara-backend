namespace FerreCompara.Api.DTOs
{
    public class ProductCreateDto
    {
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public int? CategoriaId { get; set; }
        public string? CategoriaNombre { get; set; }
        public string? Marca { get; set; }
        public string? ImagenUrl { get; set; }
        
        // Datos iniciales de inventario para este producto
        public decimal PrecioInicial { get; set; }
        public int TieneStock { get; set; } = 1;
    }
}
