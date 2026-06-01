using FerreCompara.Api.Models;
using FerreCompara.Api.DTOs;
using Supabase;

namespace FerreCompara.Api.Services
{
    public interface IInventoryService
    {
        Task<List<InventoryModel>> GetComparisonAsync(int productId);
        Task<List<InventoryModel>> GetStoreInventoryAsync(int storeId);
        Task<bool> UpdateItemAsync(int inventoryId, UpdateInventoryItemDto update);
        Task<bool> SyncInventoryAsync(int storeId, List<SyncItemDto> items);
    }

    public class InventoryService : IInventoryService
    {
        private readonly Client _supabaseClient;

        public InventoryService(Client supabaseClient)
        {
            _supabaseClient = supabaseClient;
        }

        public async Task<List<InventoryModel>> GetComparisonAsync(int productId)
        {
            var response = await _supabaseClient
                .From<InventoryModel>()
                .Where(i => i.ProductoId == productId)
                .Order(i => i.Precio, Postgrest.Constants.Ordering.Ascending)
                .Get();

            return response.Models;
        }

        public async Task<List<InventoryModel>> GetStoreInventoryAsync(int storeId)
        {
            var response = await _supabaseClient
                .From<InventoryModel>()
                .Where(i => i.TiendaId == storeId)
                .Get();

            return response.Models;
        }

        public async Task<bool> UpdateItemAsync(int inventoryId, UpdateInventoryItemDto update)
        {
            var request = _supabaseClient
                .From<InventoryModel>()
                .Where(i => i.Id == inventoryId);

            if (update.Price.HasValue) request = request.Set(i => i.Precio, update.Price.Value);
            if (update.Stock.HasValue) request = request.Set(i => i.Stock, update.Stock.Value);
            if (update.Offer.HasValue) request = request.Set(i => i.Oferta, update.Offer.Value);

            var response = await request.Update();
            return response.Models.Count > 0;
        }

        public async Task<bool> SyncInventoryAsync(int storeId, List<SyncItemDto> items)
        {
            // Lógica simplificada: para cada item, buscar el producto y actualizar/insertar en inventario
            foreach (var item in items)
            {
                // 1. Buscar producto por nombre (o marca)
                var productResponse = await _supabaseClient
                    .From<ProductModel>()
                    .Filter(p => p.Nombre, Postgrest.Constants.Operator.ILike, item.ProductName)
                    .Single();

                if (productResponse != null)
                {
                    // 2. Upsert en la tabla inventario
                    var inventoryItem = new InventoryModel
                    {
                        TiendaId = storeId,
                        ProductoId = productResponse.Id,
                        Precio = item.Price,
                        Stock = item.Stock,
                        Oferta = item.Offer
                    };

                    await _supabaseClient.From<InventoryModel>().Upsert(inventoryItem);
                }
            }

            return true;
        }
    }
}
