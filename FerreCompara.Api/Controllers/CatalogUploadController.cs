using FerreCompara.Api.DTOs;
using FerreCompara.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FerreCompara.Api.Controllers
{
    [ApiController]
    [Route("api/catalog/upload")]
    public class CatalogUploadController : BaseApiController
    {
        private readonly ICatalogUploadService _catalogUploadService;
        private readonly ILogger<CatalogUploadController> _logger;

        public CatalogUploadController(
            ICatalogUploadService catalogUploadService,
            ILogger<CatalogUploadController> logger,
            Supabase.Client supabaseClient)
            : base(supabaseClient)
        {
            _catalogUploadService = catalogUploadService;
            _logger = logger;
        }

        [HttpPost]
        [RequestSizeLimit(10_000_000)]
        [RequestFormLimits(MultipartBodyLengthLimit = 10_000_000)]
        public async Task<IActionResult> UploadCatalog([FromForm] IFormFile file)
        {
            _logger.LogInformation("Inicio de carga de catálogo. Archivo: {FileName}", file?.FileName ?? "(sin archivo)");

            var tiendaId = await GetMyStoreIdAsync();
            if (tiendaId == null || tiendaId <= 0)
                return Unauthorized();

            try
            {
                var result = await _catalogUploadService.ProcessUploadAsync(file!, tiendaId.Value);
                _logger.LogInformation("Catálogo procesado exitosamente. UploadId: {UploadId}, Filas: {RowCount}", result.UploadId, result.RowCount);
                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                _logger.LogError(ex, "Error de validación al procesar catálogo para tienda {TiendaId}", tiendaId);
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Error de operación al procesar catálogo para tienda {TiendaId}", tiendaId);
                return UnprocessableEntity(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error interno al procesar catálogo para tienda {TiendaId}", tiendaId);
                return StatusCode(500, "Error interno al procesar el archivo");
            }
        }

        [HttpPost("{uploadId}/preview")]
        public async Task<IActionResult> Preview(Guid uploadId)
        {
            _logger.LogInformation("Inicio de preview para UploadId: {UploadId}", uploadId);

            var tiendaId = await GetMyStoreIdAsync();
            if (tiendaId == null || tiendaId <= 0)
                return Unauthorized();

            try
            {
                var result = await _catalogUploadService.PreviewUploadAsync(uploadId, tiendaId.Value);
                _logger.LogInformation("Preview exitoso. UploadId: {UploadId}, Nuevos: {N}, Existentes: {E}, Errores: {Err}",
                    uploadId, result.Resumen.NuevosCount, result.Resumen.ExistentesCount, result.Resumen.ErroresCount);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error interno en preview para UploadId: {UploadId}", uploadId);
                return StatusCode(500, "Error interno al ejecutar el preview");
            }
        }

        [HttpPost("{uploadId}/commit")]
        public async Task<IActionResult> Commit(Guid uploadId, [FromQuery] string strategy = "UpdateExisting")
        {
            _logger.LogInformation("Inicio de commit para UploadId: {UploadId}, Strategy: {Strategy}", uploadId, strategy);

            var tiendaId = await GetMyStoreIdAsync();
            if (tiendaId == null || tiendaId <= 0)
                return Unauthorized();

            try
            {
                var result = await _catalogUploadService.CommitUploadAsync(uploadId, strategy, tiendaId.Value);
                _logger.LogInformation("Commit exitoso. UploadId: {UploadId}, Insertados: {Ins}, Actualizados: {Upd}, Productos nuevos: {Prod}, Errores: {Err}",
                    uploadId, result.InsertedInventory, result.UpdatedInventory, result.CreatedProducts, result.Failed);
                return Ok(result);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error interno en commit para UploadId: {UploadId}", uploadId);
                return StatusCode(500, "Error interno al ejecutar el commit");
            }
        }

        [HttpDelete("{uploadId}/rows/{rowNumber}")]
        public async Task<IActionResult> DeleteRow(Guid uploadId, int rowNumber)
        {
            var tiendaId = await GetMyStoreIdAsync();
            if (tiendaId == null || tiendaId <= 0)
                return Unauthorized();

            try
            {
                await _catalogUploadService.DeleteRowAsync(uploadId, rowNumber, tiendaId.Value);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar fila {RowNumber} del upload {UploadId}", rowNumber, uploadId);
                return StatusCode(500, "Error interno al eliminar la fila");
            }
        }

        [HttpPatch("{uploadId}/rows/{rowNumber}")]
        public async Task<IActionResult> UpdateRow(Guid uploadId, int rowNumber, [FromBody] UpdateRowDto dto)
        {
            var tiendaId = await GetMyStoreIdAsync();
            if (tiendaId == null || tiendaId <= 0)
                return Unauthorized();

            try
            {
                var row = await _catalogUploadService.UpdateRowAsync(uploadId, rowNumber, dto, tiendaId.Value);
                return Ok(row);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar fila {RowNumber} del upload {UploadId}", rowNumber, uploadId);
                return StatusCode(500, "Error interno al actualizar la fila");
            }
        }
    }
}
