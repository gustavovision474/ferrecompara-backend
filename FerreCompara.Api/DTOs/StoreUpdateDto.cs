using System.Collections.Generic;

namespace FerreCompara.Api.DTOs
{
    public class StoreUpdateDto
    {
        public string? Nombre { get; set; }
        public string? Telefono { get; set; }
        public string? Direccion { get; set; }
        public string? ImagenPortadaUrl { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public string? City { get; set; }
        public List<HorarioUpdateDto>? Horarios { get; set; }
    }

    public class HorarioUpdateDto
    {
        public int DiaSemana { get; set; }
        public string? HoraApertura { get; set; }
        public string? HoraCierre { get; set; }
        public bool EstaCerrado { get; set; }
    }
}
