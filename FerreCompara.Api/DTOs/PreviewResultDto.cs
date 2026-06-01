namespace FerreCompara.Api.DTOs
{
    public class PreviewResultDto
    {
        public Guid UploadId { get; set; }
        public int TotalRows { get; set; }
        public List<PreviewRowNuevoDto> Nuevos { get; set; } = new();
        public List<PreviewRowExistenteDto> Existentes { get; set; } = new();
        public List<PreviewRowErrorDto> Errores { get; set; } = new();
        public PreviewResumenDto Resumen { get; set; } = new();
    }

    public class PreviewRowNuevoDto
    {
        public int RowNumber { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public decimal Precio { get; set; }
        public int Stock { get; set; }
        public string Categoria { get; set; } = string.Empty;
    }

    public class PreviewRowExistenteDto
    {
        public int RowNumber { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public int ProductoIdExistente { get; set; }
        public bool YaEnInventario { get; set; }
        public decimal PrecioNuevo { get; set; }
        public int StockNuevo { get; set; }
    }

    public class PreviewRowErrorDto
    {
        public int RowNumber { get; set; }
        public string Motivo { get; set; } = string.Empty;
        public Dictionary<string, string> RawData { get; set; } = new();
    }

    public class PreviewResumenDto
    {
        public int NuevosCount { get; set; }
        public int ExistentesCount { get; set; }
        public int ErroresCount { get; set; }
    }
}
