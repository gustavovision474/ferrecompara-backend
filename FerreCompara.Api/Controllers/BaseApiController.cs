using System.Security.Claims;
using FerreCompara.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Supabase;

namespace FerreCompara.Api.Controllers
{
    public abstract class BaseApiController : ControllerBase
    {
        protected readonly Client _supabaseClient;

        protected BaseApiController(Client supabaseClient)
        {
            _supabaseClient = supabaseClient;
        }

        /**
         * Este método valida el token manualmente usando el SDK de Supabase.
         * Devuelve el ID de la tienda del usuario autenticado.
         */
        protected async Task<int?> GetMyStoreIdAsync()
        {
            try 
            {
                // 1. Obtener el token del header Authorization
                var authHeader = Request.Headers["Authorization"].ToString();
                if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
                {
                    Console.WriteLine("⚠️ No se encontró header Authorization o formato inválido.");
                    return null;
                }

                var token = authHeader.Substring(7);

                // 2. Validar el token con Supabase
                // Esto nos asegura que el token es válido y vigente
                var userResponse = await _supabaseClient.Auth.GetUser(token);
                if (userResponse == null) 
                {
                    Console.WriteLine("❌ Token rechazado por Supabase.");
                    return null;
                }

                var userId = userResponse.Id;
                Console.WriteLine($"✅ Usuario validado por Supabase: {userId}");

                // 3. Buscar la tienda asociada en la tabla profiles
                var profileResponse = await _supabaseClient
                    .From<ProfileModel>()
                    .Filter("id", Postgrest.Constants.Operator.Equals, userId)
                    .Get();

                var storeId = profileResponse.Models.FirstOrDefault()?.TiendaId;
                Console.WriteLine(storeId != null ? $"✅ Tienda ID encontrada: {storeId}" : "⚠️ El usuario no tiene una tienda asociada.");
                
                return storeId;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error crítico en GetMyStoreIdAsync: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Obtiene el UUID del usuario autenticado desde el token JWT (claim "sub").
        /// Funciona para clientes y para tiendas.
        /// </summary>
        protected string? GetCurrentUserId()
        {
            // El JWT de Supabase usa el claim "sub" como el UUID del usuario
            var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? User.FindFirstValue("sub");

            if (!string.IsNullOrEmpty(sub)) return sub;

            // Fallback: leer el token manualmente del header
            var authHeader = Request.Headers["Authorization"].ToString();
            if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer ")) return null;

            try
            {
                var token = authHeader.Substring(7);
                var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
                var jwt = handler.ReadJwtToken(token);
                return jwt.Subject; // "sub" claim
            }
            catch { return null; }
        }
    }
}
