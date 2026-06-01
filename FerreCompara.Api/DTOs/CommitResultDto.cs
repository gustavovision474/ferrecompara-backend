using Newtonsoft.Json;

namespace FerreCompara.Api.DTOs
{
    public class CommitResultDto
    {
        [JsonProperty("inserted_inventory")]
        public int InsertedInventory { get; set; }

        [JsonProperty("updated_inventory")]
        public int UpdatedInventory { get; set; }

        [JsonProperty("created_products")]
        public int CreatedProducts { get; set; }

        [JsonProperty("skipped_categories")]
        public int SkippedCategories { get; set; }

        [JsonProperty("skipped")]
        public int Skipped { get; set; }

        [JsonProperty("failed")]
        public int Failed { get; set; }
    }
}
