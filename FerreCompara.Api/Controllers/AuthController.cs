using Microsoft.AspNetCore.Mvc;
using Supabase;

namespace FerreCompara.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly Client _supabaseClient;

        public AuthController(Client supabaseClient)
        {
            _supabaseClient = supabaseClient;
        }

        public class LoginRequest
        {
            public string Email { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            try
            {
                var session = await _supabaseClient.Auth.SignIn(request.Email, request.Password);
                
                if (session == null || session.User == null)
                    return Unauthorized("Credenciales inválidas.");

                return Ok(new 
                { 
                    AccessToken = session.AccessToken,
                    UserId = session.User.Id,
                    Email = session.User.Email
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Error = ex.Message });
            }
        }

        public class UpdateProfileRequest
        {
            public string? Nombre { get; set; }
            public string? Telefono { get; set; }
            public string? Ciudad { get; set; }
            public string? Direccion { get; set; }
            public string? AvatarUrl { get; set; }
        }

        [HttpPut("profile/{userId}")]
        public async Task<IActionResult> UpdateProfile(string userId, [FromBody] UpdateProfileRequest request)
        {
            try
            {
                var query = _supabaseClient.From<Models.ProfileModel>()
                    .Where(p => p.Id == userId);

#pragma warning disable CS8603
                if (request.Nombre != null) query = query.Set(p => p.NombreCompleto, request.Nombre);
                if (request.Telefono != null) query = query.Set(p => p.Telefono, request.Telefono);
                if (request.Ciudad != null) query = query.Set(p => p.Ciudad, request.Ciudad);
                if (request.Direccion != null) query = query.Set(p => p.Direccion, request.Direccion);
                if (request.AvatarUrl != null) query = query.Set(p => p.AvatarUrl, request.AvatarUrl);
#pragma warning restore CS8603

                await query.Update();

                return Ok(new { message = "Perfil actualizado con éxito" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Error = ex.Message });
            }
        }

        [HttpPost("upload-avatar/{userId}")]
        public async Task<IActionResult> UploadAvatar(string userId, IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest("Archivo vacío.");

            try
            {
                using var ms = new MemoryStream();
                await file.CopyToAsync(ms);
                var fileBytes = ms.ToArray();

                var fileName = $"avatar_{userId}_{DateTime.UtcNow.Ticks}{Path.GetExtension(file.FileName)}";
                var storage = _supabaseClient.Storage.From("logos");
                
                await storage.Upload(fileBytes, fileName, new Supabase.Storage.FileOptions 
                { 
                    ContentType = file.ContentType 
                });

                var publicUrl = storage.GetPublicUrl(fileName);

                // Guardamos directamente en la base de datos la URL del nuevo avatar
#pragma warning disable CS8603
                await _supabaseClient.From<Models.ProfileModel>()
                    .Where(p => p.Id == userId)
                    .Set(p => p.AvatarUrl, publicUrl)
                    .Update();
#pragma warning restore CS8603

                return Ok(new { url = publicUrl });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
