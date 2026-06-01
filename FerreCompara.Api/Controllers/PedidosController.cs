using FerreCompara.Api.DTOs;
using FerreCompara.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Supabase;

namespace FerreCompara.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PedidosController : BaseApiController
    {
        private readonly IPedidoService _pedidoService;

        public PedidosController(Client supabaseClient, IPedidoService pedidoService)
            : base(supabaseClient)
        {
            _pedidoService = pedidoService;
        }

        // ──────────────────────────────────────────────────────────────────────
        // POST api/pedidos
        // El cliente envía su carrito y se crea el pedido en la BD
        // ──────────────────────────────────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> CrearPedido([FromBody] CrearPedidoDto dto)
        {
            if (dto.Items == null || !dto.Items.Any())
                return BadRequest(new { mensaje = "El pedido debe tener al menos un producto." });

            var clienteId = GetCurrentUserId();
            if (string.IsNullOrEmpty(clienteId))
                return Unauthorized(new { mensaje = "Debes iniciar sesión para hacer un pedido." });

            var resultado = await _pedidoService.CrearPedidoAsync(clienteId, dto);
            return CreatedAtAction(nameof(GetMisPedidos), null, resultado);
        }

        // ──────────────────────────────────────────────────────────────────────
        // GET api/pedidos/mis-pedidos
        // El cliente ve su historial de pedidos
        // ──────────────────────────────────────────────────────────────────────
        [HttpGet("mis-pedidos")]
        public async Task<IActionResult> GetMisPedidos()
        {
            var clienteId = GetCurrentUserId();
            if (string.IsNullOrEmpty(clienteId))
                return Unauthorized();

            var pedidos = await _pedidoService.GetPedidosClienteAsync(clienteId);
            return Ok(pedidos);
        }

        // ──────────────────────────────────────────────────────────────────────
        // GET api/pedidos/tienda
        // La tienda ve los pedidos que recibió (requiere rol tienda)
        // ──────────────────────────────────────────────────────────────────────
        [HttpGet("tienda")]
        public async Task<IActionResult> GetPedidosTienda()
        {
            var tiendaId = await GetMyStoreIdAsync();
            if (tiendaId == null)
                return Unauthorized(new { mensaje = "No tienes una tienda vinculada." });

            var pedidos = await _pedidoService.GetPedidosTiendaAsync(tiendaId.Value);
            return Ok(pedidos);
        }

        // ──────────────────────────────────────────────────────────────────────
        // PATCH api/pedidos/{id}/estado
        // La tienda actualiza el estado del pedido
        // ──────────────────────────────────────────────────────────────────────
        [HttpPatch("{id}/estado")]
        public async Task<IActionResult> ActualizarEstado(long id, [FromBody] ActualizarEstadoPedidoDto dto)
        {
            var tiendaId = await GetMyStoreIdAsync();
            if (tiendaId == null)
                return Unauthorized(new { mensaje = "No tienes una tienda vinculada." });

            var ok = await _pedidoService.ActualizarEstadoAsync(id, tiendaId.Value, dto.Estado);
            if (!ok) return BadRequest(new { mensaje = "No se pudo actualizar el estado." });

            return Ok(new { mensaje = $"Pedido #{id} actualizado a '{dto.Estado}'." });
        }
    }
}
