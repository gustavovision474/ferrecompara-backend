using FerreCompara.Api.DTOs;
using FerreCompara.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FerreCompara.Api.Controllers
{
    [ApiController]
    [Route("api")]
    public class DashboardController : BaseApiController
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService, Supabase.Client supabaseClient) 
            : base(supabaseClient)
        {
            _dashboardService = dashboardService;
        }

        [Authorize]
        [HttpGet("dashboard/summary")]
        public async Task<IActionResult> GetSummary()
        {
            var storeId = await GetMyStoreIdAsync();
            if (storeId == null) return Unauthorized("Usuario no vinculado a una tienda.");

            var summary = await _dashboardService.GetSummaryAsync(storeId.Value);
            return Ok(summary);
        }

        [Authorize]
        [HttpGet("stats/{storeId}")]
        public async Task<IActionResult> GetStats(int storeId)
        {
            var stats = await _dashboardService.GetStatsAsync(storeId);
            return Ok(stats);
        }

        [Authorize]
        [HttpPatch("inventory/update-price")]
        public async Task<IActionResult> UpdatePrice([FromBody] UpdatePriceDto request)
        {
            var success = await _dashboardService.UpdatePriceAsync(request);
            if (!success) return BadRequest("No se pudo actualizar el precio o el ítem no existe.");
            
            return Ok(new { message = "Precio actualizado correctamente." });
        }
    }
}
