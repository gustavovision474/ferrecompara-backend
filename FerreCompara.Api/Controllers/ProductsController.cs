using FerreCompara.Api.Services;
using FerreCompara.Api.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Supabase;

namespace FerreCompara.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : BaseApiController
    {
        private readonly IProductService _productService;

        public ProductsController(Client supabaseClient, IProductService productService) : base(supabaseClient)
        {
            _productService = productService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? q, [FromQuery] string? city)
        {
            var products = await _productService.GetProductosUIAsync(q, city);
            return Ok(products);
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyProducts()
        {
            var storeId = await GetMyStoreIdAsync();
            if (storeId == null) return Unauthorized("No tienes una tienda vinculada.");

            var products = await _productService.GetMyProductosUIAsync(storeId.Value);
            return Ok(products);
        }

        [HttpGet("debug/my")]
        public async Task<IActionResult> DebugGetMyProducts()
        {
            var products = await _productService.GetMyProductosUIAsync(1); // Tienda 1 harcodeada
            return Ok(products);
        }

        [HttpGet("store/{storeId}")]
        [AllowAnonymous] // Permite a los clientes ver el catálogo sin iniciar sesión
        public async Task<IActionResult> GetStoreProducts(int storeId)
        {
            var products = await _productService.GetMyProductosUIAsync(storeId);
            return Ok(products);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null) return NotFound("Producto no encontrado.");
            return Ok(product);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ProductCreateDto request)
        {
            var storeId = await GetMyStoreIdAsync();
            if (storeId == null) return Unauthorized("No tienes una tienda vinculada.");

            var newProduct = await _productService.CreateProductAsync(request, storeId.Value);
            if (newProduct == null) return BadRequest("No se pudo crear el producto.");

            return CreatedAtAction(nameof(GetById), new { id = newProduct.Id }, new { id = newProduct.Id, nombre = newProduct.Nombre });
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] ProductCreateDto request)
        {
            var storeId = await GetMyStoreIdAsync();
            if (storeId == null) return Unauthorized("No tienes una tienda vinculada.");

            var success = await _productService.UpdateProductAsync(id, request, storeId.Value);
            if (!success) return BadRequest("No se pudo actualizar el producto.");

            return Ok(new { message = "Producto actualizado correctamente." });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var storeId = await GetMyStoreIdAsync();
            if (storeId == null) return Unauthorized("No tienes una tienda vinculada.");
 
            var success = await _productService.DeleteProductAsync(id, storeId.Value);
            if (!success) return BadRequest("No se pudo eliminar el producto.");
 
            return Ok(new { message = "Producto eliminado correctamente." });
        }
    }
}
