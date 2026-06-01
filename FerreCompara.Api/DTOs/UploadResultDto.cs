namespace FerreCompara.Api.DTOs
{
    public class UploadResultDto
    {
        public Guid UploadId { get; set; }
        public List<string> DetectedHeaders { get; set; } = new();
        public Dictionary<string, string> SuggestedMapping { get; set; } = new();
        public int RowCount { get; set; }
        public bool RequiresMappingConfirmation { get; set; }
    }
}
