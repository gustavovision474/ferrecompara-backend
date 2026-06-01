using FerreCompara.Api.DTOs;
using FerreCompara.Api.Models;
using FerreCompara.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FerreCompara.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StoresController : BaseApiController
    {
        private readonly IStoreService _storeService;

        public StoresController(IStoreService storeService, Supabase.Client supabaseClient) 
            : base(supabaseClient)
        {
            _storeService = storeService;
        }

        [HttpPut("me")]
        public async Task<IActionResult> UpdateProfile([FromBody] StoreUpdateDto request)
        {
            Console.WriteLine($"📧 Petición recibida en UpdateProfile.");
            
            // 1. Obtener y validar token
            var authHeader = Request.Headers["Authorization"].ToString();
            if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
                return Unauthorized();

            var token = authHeader.Substring(7);
            var userResponse = await _supabaseClient.Auth.GetUser(token);
            if (userResponse == null) return Unauthorized();

            var userId = userResponse.Id;
            Console.WriteLine($"✅ Usuario autenticado: {userId}");

            // 2. Buscar el perfil del usuario
            var profileResp = await _supabaseClient
                .From<ProfileModel>()
                .Filter("id", Postgrest.Constants.Operator.Equals, userId)
                .Get();
            var profile = profileResp.Models.FirstOrDefault();
            if (profile == null) return Unauthorized();

            int storeId;

            // 3. Si el usuario ya tiene una tienda, solo actualizar
            if (profile.TiendaId.HasValue)
            {
                storeId = profile.TiendaId.Value;
                Console.WriteLine($"✅ Tienda existente: {storeId}");
            }
            else
            {
                // 4. Crear una nueva tienda y vincularla al perfil
                Console.WriteLine("🆕 Usuario sin tienda — creando nueva...");
                var nuevaTienda = new StoreModel
                {
                    Nombre = request.Nombre ?? "Mi ferretería",
                    Telefono = request.Telefono,
                    Direccion = request.Direccion,
                    City = request.City,
                    Activa = true  // activa desde el registro
                };
                var insertResp = await _supabaseClient.From<StoreModel>().Insert(nuevaTienda);
                var tiendaCreada = insertResp.Models.FirstOrDefault();
                if (tiendaCreada == null) return StatusCode(500, "No se pudo crear la tienda.");

                storeId = tiendaCreada.Id;
                Console.WriteLine($"✅ Tienda creada con ID: {storeId}");

                // 5. Actualizar el perfil con el nuevo tienda_id
#pragma warning disable CS8603
                await _supabaseClient
                    .From<ProfileModel>()
                    .Filter("id", Postgrest.Constants.Operator.Equals, userId)
                    .Set(p => p.TiendaId, storeId)
                    .Update();
#pragma warning restore CS8603
                Console.WriteLine($"✅ Perfil vinculado a tienda {storeId}");
            }

            Console.WriteLine($"📦 Actualizando tienda {storeId}. Datos -> Tel: {request.Telefono}, Dir: {request.Direccion}");
            var success = await _storeService.UpdateStoreProfileAsync(storeId, request);
            return success ? Ok(new { message = "Perfil actualizado.", storeId }) : BadRequest();
        }

        [HttpGet]
        public async Task<IActionResult> GetStores([FromQuery] string? city)
        {
            var stores = await _storeService.GetTiendasUIAsync(city);
            return Ok(stores);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetStore(int id)
        {
            var store = await _storeService.GetStoreByIdAsync(id);
            if (store == null) return NotFound();
            return Ok(store);
        }
        [HttpPost("me/photo")]
        public async Task<IActionResult> UploadPhoto(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("No se proporcionó ningún archivo.");

            var storeId = await GetMyStoreIdAsync();
            if (storeId == null) return Unauthorized();

            try
            {
                // 1. Convertir archivo a byte[]
                byte[] fileBytes;
                using (var ms = new MemoryStream())
                {
                    await file.CopyToAsync(ms);
                    fileBytes = ms.ToArray();
                }

                var fileName = $"tienda_{storeId}_{DateTime.UtcNow.Ticks}{Path.GetExtension(file.FileName)}";

                // 2. Subir al Storage de Supabase (Bucket "tiendas")
                var storageResponse = await _supabaseClient.Storage
                    .From("tiendas")
                    .Upload(fileBytes, fileName);

                if (string.IsNullOrEmpty(storageResponse))
                    return BadRequest("Error al subir la imagen al almacenamiento.");

                // 3. Obtener URL pública
                var photoUrl = _supabaseClient.Storage
                    .From("tiendas")
                    .GetPublicUrl(fileName);

                // 4. Actualizar la base de datos
                var success = await _storeService.UpdateStorePhotoAsync(storeId.Value, photoUrl);

                if (success) return Ok(new { url = photoUrl });
                return StatusCode(500, "Error al actualizar la URL de la imagen en la base de datos.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error en UploadPhoto: {ex.Message}");
                return StatusCode(500, $"Error interno: {ex.Message}");
            }
        }
    }
}
