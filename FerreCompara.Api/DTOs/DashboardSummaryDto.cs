namespace FerreCompara.Api.DTOs
{
    public class DashboardSummaryDto
    {
        public int PhoneClicks { get; set; }
        public int WinsCount { get; set; }
        public int ProfileVisits { get; set; }
        public List<WeeklyViewsDto> WeeklyViews { get; set; } = new();
    }

    public class WeeklyViewsDto
    {
        public string Day { get; set; } = string.Empty;
        public int Views { get; set; }
    }
}
