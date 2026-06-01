using FerreCompara.Api.Models;
using FerreCompara.Api.DTOs;
using Supabase;

namespace FerreCompara.Api.Services
{
    public interface IDashboardService
    {
        Task<DashboardSummaryDto> GetSummaryAsync(int storeId);
        Task<object> GetStatsAsync(int storeId);
        Task<bool> UpdatePriceAsync(UpdatePriceDto request);
    }

    public class DashboardService : IDashboardService
    {
        private readonly Client _supabaseClient;

        public DashboardService(Client supabaseClient)
        {
            _supabaseClient = supabaseClient;
        }

        public async Task<DashboardSummaryDto> GetSummaryAsync(int storeId)
        {
            // 1. Clics en teléfono (desde tabla click_stats)
            var clicksResponse = await _supabaseClient
                .From<ClickStatModel>()
                .Where(c => c.StoreId == storeId)
                .Get();
            
            // 2. Gráfico semanal (MOCK por ahora, idealmente se agrupa por fecha)
            var weekly = new List<WeeklyViewsDto>
            {
                new() { Day = "Lun", Views = 120 },
                new() { Day = "Mar", Views = 150 },
                new() { Day = "Mie", Views = 180 },
                new() { Day = "Jue", Views = 140 },
                new() { Day = "Vie", Views = 210 },
                new() { Day = "Sab", Views = 90 },
                new() { Day = "Dom", Views = 40 }
            };

            return new DashboardSummaryDto
            {
                PhoneClicks = clicksResponse.Models.Count,
                WinsCount = 15, // Mock: Lógica de "comparaciones ganadas"
                ProfileVisits = 450, // Mock: Lógica de visitas al perfil
                WeeklyViews = weekly
            };
        }

        public async Task<object> GetStatsAsync(int storeId)
        {
            // Ejemplo de estadísticas usando la tabla de clics
            var response = await _supabaseClient
                .From<ClickStatModel>()
                .Where(c => c.StoreId == storeId)
                .Get();

            return new 
            {
                TotalClicks = response.Models.Count,
                ComparisonsWon = 15, // Lógica simulada
                Views = 150 // Lógica simulada
            };
        }

        public async Task<bool> UpdatePriceAsync(UpdatePriceDto request)
        {
            var response = await _supabaseClient
                .From<InventoryModel>()
                .Where(i => i.Id == request.InventoryId)
                .Set(i => i.Precio, request.NewPrice)
                .Update();

            return response.Models.Count > 0;
        }
    }
}
