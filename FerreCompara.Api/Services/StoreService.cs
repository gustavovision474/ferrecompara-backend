using FerreCompara.Api.Models;
using FerreCompara.Api.DTOs;
using Supabase;

namespace FerreCompara.Api.Services
{
    public interface IStoreService
    {
        Task<List<TiendaUI>> GetTiendasUIAsync(string? city = null);
        Task<StoreModel?> GetStoreByIdAsync(int id);
        Task<bool> UpdateStoreProfileAsync(int storeId, StoreUpdateDto update);
        Task<bool> UpdateStorePhotoAsync(int storeId, string photoUrl);
    }

    public class StoreService : IStoreService
    {
        private readonly Client _supabaseClient;

        public StoreService(Client supabaseClient)
        {
            _supabaseClient = supabaseClient;
        }

        public async Task<List<TiendaUI>> GetTiendasUIAsync(string? city = null)
        {
            var query = _supabaseClient
                .From<StoreModel>()
                .Where(t => t.Activa == true);

            if (!string.IsNullOrEmpty(city))
            {
                // Buscar el ID de la ciudad en la tabla ciudades
                var ciudadResp = await _supabaseClient.From<CiudadModel>()
                    .Filter(c => c.Nombre, Postgrest.Constants.Operator.ILike, $"%{city}%")
                    .Get();
                
                var ciudadObj = ciudadResp.Models.FirstOrDefault();

                // Siempre filtramos también por texto para incluir tiendas
                // que solo tienen el campo 'city' (sin ciudad_id)
                List<StoreModel> todas = new();

#pragma warning disable CS8603
                if (ciudadObj != null)
                {
                    var porId = await _supabaseClient.From<StoreModel>()
                        .Where(t => t.Activa == true)
                        .Where(t => t.CiudadId == ciudadObj.Id)
                        .Order(t => t.Rating, Postgrest.Constants.Ordering.Descending)
                        .Get();
                    todas.AddRange(porId.Models);
                }

                var porTexto = await _supabaseClient.From<StoreModel>()
                    .Where(t => t.Activa == true)
                    .Filter("city", Postgrest.Constants.Operator.ILike, $"%{city}%")
                    .Order(t => t.Rating, Postgrest.Constants.Ordering.Descending)
                    .Get();
#pragma warning restore CS8603

                // Unir y deduplicar por Id
                todas.AddRange(porTexto.Models);
                var tiendas = todas
                    .GroupBy(t => t.Id)
                    .Select(g => g.First())
                    .OrderByDescending(t => t.Rating ?? 0)
                    .ToList();

                return tiendas.Select(t => new TiendaUI
                {
                    Id = t.Id.ToString(),
                    Name = t.Nombre,
                    Address = t.Direccion ?? "",
                    City = t.Ciudades?.Nombre ?? t.City ?? city ?? "",
                    Phone = t.Telefono ?? "",
                    Rating = t.Rating ?? 0.0,
                    Reviews = t.TotalResenas ?? 0,
                    Image = t.ImagenPortadaUrl ?? "https://images.unsplash.com/photo-1513467655676-561b7d489a88",
                    Status = (t.Activa ?? false) ? "open" : "closed",
                    Distance = "",
                    Categories = new List<string>(),
                    Latitud = t.Latitud,
                    Longitud = t.Longitud,
                    Direccion = t.Direccion
                }).ToList();
            }

#pragma warning disable CS8603
            var response = await query
                .Order(t => t.Rating, Postgrest.Constants.Ordering.Descending)
                .Get();
#pragma warning restore CS8603

            var tiendas2 = response.Models;

            return tiendas2.Select(t => new TiendaUI
            {
                Id = t.Id.ToString(),
                Name = t.Nombre,
                Address = t.Direccion ?? "",
                City = t.Ciudades?.Nombre ?? t.City ?? "",
                Phone = t.Telefono ?? "",
                Rating = t.Rating ?? 0.0,
                Reviews = t.TotalResenas ?? 0,
                Image = t.ImagenPortadaUrl ?? "https://images.unsplash.com/photo-1513467655676-561b7d489a88",
                Status = (t.Activa ?? false) ? "open" : "closed",
                Distance = "",
                Categories = new List<string>(),
                Latitud = t.Latitud,
                Longitud = t.Longitud,
                Direccion = t.Direccion
            }).ToList();
        }

        public async Task<StoreModel?> GetStoreByIdAsync(int id)
        {
            var response = await _supabaseClient.From<StoreModel>().Where(t => t.Id == id).Single();
            return response;
        }

        public async Task<bool> UpdateStoreProfileAsync(int storeId, StoreUpdateDto update)
        {
            try 
            {
                // 1. Actualizar datos básicos de la tienda
                var request = _supabaseClient
                    .From<StoreModel>()
                    .Where(t => t.Id == storeId);

#pragma warning disable CS8603
                if (update.Nombre != null) request = request.Set(t => t.Nombre, update.Nombre);
                if (update.Telefono != null) request = request.Set(t => t.Telefono, update.Telefono);
                if (update.ImagenPortadaUrl != null) request = request.Set(t => t.ImagenPortadaUrl, update.ImagenPortadaUrl);
                if (update.Direccion != null) request = request.Set(t => t.Direccion, update.Direccion);
                if (update.Latitud != null) request = request.Set(t => t.Latitud, update.Latitud);
                if (update.Longitud != null) request = request.Set(t => t.Longitud, update.Longitud);
                if (update.City != null) request = request.Set(t => t.City, update.City);

                // Buscar y asignar ciudad_id automáticamente si viene la ciudad
                if (!string.IsNullOrEmpty(update.City))
                {
                    var ciudadResp = await _supabaseClient.From<CiudadModel>()
                        .Filter(c => c.Nombre, Postgrest.Constants.Operator.ILike, $"%{update.City}%")
                        .Get();
                    var ciudadObj = ciudadResp.Models.FirstOrDefault();
                    if (ciudadObj != null)
                        request = request.Set(t => t.CiudadId, ciudadObj.Id);
                }
#pragma warning restore CS8603

                await request.Update();

                // 2. Actualizar horarios si vienen en la petición
                if (update.Horarios != null && update.Horarios.Count > 0)
                {
                    Console.WriteLine($"🕒 Actualizando {update.Horarios.Count} horarios para tienda {storeId}");
                    
                    // Mapeamos los DTOs a modelos de la base de datos
                    var horarioModels = update.Horarios.Select(h => new HorarioTiendaModel
                    {
                        TiendaId = storeId,
                        DiaSemana = h.DiaSemana,
                        HoraApertura = h.HoraApertura,
                        HoraCierre = h.HoraCierre,
                        EstaCerrado = h.EstaCerrado
                    }).ToList();

                    // 2a. Borrar horarios existentes para esta tienda
                    await _supabaseClient
                        .From<HorarioTiendaModel>()
                        .Where(h => h.TiendaId == storeId)
                        .Delete();

                    // 2b. Insertar los nuevos horarios
                    await _supabaseClient.From<HorarioTiendaModel>().Insert(horarioModels);

                    // 2c. Generar texto resumen para tiendas.horario
                    var resumenHorario = GenerarResumenHorario(update.Horarios);
                    Console.WriteLine($"📋 Resumen horario generado: {resumenHorario}");

#pragma warning disable CS8603
                    await _supabaseClient
                        .From<StoreModel>()
                        .Where(t => t.Id == storeId)
                        .Set(t => t.Horario, resumenHorario)
                        .Update();
#pragma warning restore CS8603
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error al actualizar tienda o horarios: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> UpdateStorePhotoAsync(int storeId, string photoUrl)
        {
            try
            {
#pragma warning disable CS8603
                await _supabaseClient
                    .From<StoreModel>()
                    .Where(t => t.Id == storeId)
                    .Set(t => t.ImagenPortadaUrl, photoUrl)
                    .Update();
#pragma warning restore CS8603
                
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error al actualizar foto de tienda: {ex.Message}");
                return false;
            }
        }

        private static string GenerarResumenHorario(List<HorarioUpdateDto> horarios)
        {
            // Nombres cortos de días (índice 0=Dom, 1=Lun...6=Sáb)
            var nombresDias = new[] { "Dom", "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb" };

            // Ordenar: Lun(1) → Sáb(6) → Dom(0)
            var ordenados = horarios
                .OrderBy(h => h.DiaSemana == 0 ? 7 : h.DiaSemana)
                .ToList();

            // Agrupar días consecutivos con el mismo horario
            var grupos = new List<(string dias, string rango)>();
            int i = 0;
            while (i < ordenados.Count)
            {
                var actual = ordenados[i];
                string clave = actual.EstaCerrado
                    ? "CERRADO"
                    : $"{FormatHora(actual.HoraApertura)}-{FormatHora(actual.HoraCierre)}";

                int j = i + 1;
                while (j < ordenados.Count)
                {
                    var sig = ordenados[j];
                    string claveSig = sig.EstaCerrado
                        ? "CERRADO"
                        : $"{FormatHora(sig.HoraApertura)}-{FormatHora(sig.HoraCierre)}";
                    if (claveSig != clave) break;
                    j++;
                }

                // Construir el rango de días
                string diaInicio = nombresDias[actual.DiaSemana];
                string diaFin = nombresDias[ordenados[j - 1].DiaSemana];
                string diasTexto = (j - i == 1) ? diaInicio : $"{diaInicio}-{diaFin}";
                string rangoTexto = actual.EstaCerrado ? "Cerrado" : clave;

                grupos.Add((diasTexto, rangoTexto));
                i = j;
            }

            return string.Join(" | ", grupos.Select(g => $"{g.dias} {g.rango}"));
        }

        private static string FormatHora(string? hora)
        {
            if (string.IsNullOrEmpty(hora)) return "";
            // Convierte "08:00" → "8:00am", "18:00" → "6:00pm"
            if (TimeSpan.TryParse(hora, out var ts))
            {
                var suffix = ts.Hours < 12 ? "am" : "pm";
                var h = ts.Hours % 12;
                if (h == 0) h = 12;
                return $"{h}:{ts.Minutes:D2}{suffix}";
            }
            return hora;
        }
    }
}
