using FerreCompara.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Supabase;

namespace FerreCompara.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MediaController : BaseApiController
    {
        private readonly IStoreService _storeService;

        public MediaController(Client supabaseClient, IStoreService storeService) : base(supabaseClient) 
        {
            _storeService = storeService;
        }

        [HttpPost("upload-store-photo")]
        public async Task<IActionResult> UploadStorePhoto(IFormFile file)
        {
            var storeId = await GetMyStoreIdAsync();
            if (storeId == null) return Unauthorized("No autorizado.");

            if (file == null || file.Length == 0) return BadRequest("Archivo vacío.");

            try
            {
                using var ms = new MemoryStream();
                await file.CopyToAsync(ms);
                var fileBytes = ms.ToArray();

                var fileName = $"tienda_{storeId}_{DateTime.UtcNow.Ticks}{Path.GetExtension(file.FileName)}";
                var storage = _supabaseClient.Storage.From("logos");
                
                await storage.Upload(fileBytes, fileName, new Supabase.Storage.FileOptions 
                { 
                    ContentType = file.ContentType 
                });

                var publicUrl = storage.GetPublicUrl(fileName);
                await _storeService.UpdateStorePhotoAsync(storeId.Value, publicUrl);

                return Ok(new { url = publicUrl });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpPost("upload-product-photo")]
        public async Task<IActionResult> UploadProductPhoto(IFormFile file)
        {
            var storeId = await GetMyStoreIdAsync();
            if (storeId == null) return Unauthorized();

            if (file == null || file.Length == 0) return BadRequest();

            try
            {
                using var ms = new MemoryStream();
                await file.CopyToAsync(ms);
                var fileBytes = ms.ToArray();

                var fileName = $"prod_{storeId}_{DateTime.UtcNow.Ticks}{Path.GetExtension(file.FileName)}";
                var storage = _supabaseClient.Storage.From("productos");
                
                await storage.Upload(fileBytes, fileName, new Supabase.Storage.FileOptions 
                { 
                    ContentType = file.ContentType 
                });

                return Ok(new { url = storage.GetPublicUrl(fileName) });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ ERROR SUBIDA: {ex.Message}");
                Console.WriteLine($"❌ STACKTRACE: {ex.StackTrace}");
                return StatusCode(500, new { error = ex.Message, detail = "Verifica que el bucket 'productos' exista en Supabase." });
            }
        }
    }
}
