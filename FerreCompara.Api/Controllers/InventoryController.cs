using FerreCompara.Api.DTOs;
using FerreCompara.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FerreCompara.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InventoryController : BaseApiController
    {
        private readonly IInventoryService _inventoryService;

        public InventoryController(IInventoryService inventoryService, Supabase.Client supabaseClient) 
            : base(supabaseClient)
        {
            _inventoryService = inventoryService;
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetMyInventory()
        {
            var storeId = await GetMyStoreIdAsync();
            if (storeId == null) return Unauthorized("No tienes una tienda vinculada.");

            var inventory = await _inventoryService.GetStoreInventoryAsync(storeId.Value);
            return Ok(inventory);
        }

        [Authorize]
        [HttpPatch("{inventoryId}")]
        public async Task<IActionResult> UpdateItem(int inventoryId, [FromBody] UpdateInventoryItemDto request)
        {
            var storeId = await GetMyStoreIdAsync();
            if (storeId == null) return Unauthorized();

            // Verificar propiedad (opcional pero recomendado)
            var inventory = await _inventoryService.GetStoreInventoryAsync(storeId.Value);
            if (!inventory.Any(i => i.Id == inventoryId)) return Forbid("No tienes permiso sobre este ítem.");

            var success = await _inventoryService.UpdateItemAsync(inventoryId, request);
            return success ? Ok(new { message = "Ítem actualizado." }) : BadRequest();
        }

        [Authorize]
        [HttpPost("sync")]
        public async Task<IActionResult> Sync([FromBody] List<SyncItemDto> items)
        {
            var storeId = await GetMyStoreIdAsync();
            if (storeId == null) return Unauthorized();

            var success = await _inventoryService.SyncInventoryAsync(storeId.Value, items);
            return success ? Ok(new { message = "Sincronización completada." }) : BadRequest();
        }
    }
}
