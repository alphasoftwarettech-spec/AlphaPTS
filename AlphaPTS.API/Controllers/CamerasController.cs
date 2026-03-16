using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using AlphaPTS.API.Models;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CamerasController : ControllerBase
{
    private readonly CameraService _service;
    private readonly ILogger<CamerasController> _logger;

    public CamerasController(CameraService service, ILogger<CamerasController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<List<Camera>>> GetAll()
    {
        try
        {
            return Ok(await _service.GetAllAsync());
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[CamerasController.GetAll] Veritabanı hatası");
            return StatusCode(500, new { error = "Kamera listesi alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[CamerasController.GetAll] Beklenmeyen hata");
            return StatusCode(500, new { error = "Kamera listesi alınırken hata oluştu" });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Camera>> GetById(int id)
    {
        try
        {
            var camera = await _service.GetByIdAsync(id);
            if (camera == null) return NotFound(new { error = "Kamera bulunamadı" });
            return Ok(camera);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[CamerasController.GetById] Veritabanı hatası: ID={Id}", id);
            return StatusCode(500, new { error = "Kamera bilgisi alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[CamerasController.GetById] Beklenmeyen hata: ID={Id}", id);
            return StatusCode(500, new { error = "Kamera bilgisi alınırken hata oluştu" });
        }
    }

    [HttpGet("streams")]
    public async Task<ActionResult<List<CameraStreamDto>>> GetAllStreams()
    {
        try
        {
            return Ok(await _service.GetAllStreamsAsync());
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[CamerasController.GetAllStreams] Veritabanı hatası");
            return StatusCode(500, new { error = "Stream listesi alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[CamerasController.GetAllStreams] Beklenmeyen hata");
            return StatusCode(500, new { error = "Stream listesi alınırken hata oluştu" });
        }
    }

    [HttpGet("{id}/hls-url")]
    public async Task<ActionResult> GetHlsUrl(int id)
    {
        try
        {
            var url = await _service.GetHlsUrlAsync(id);
            if (string.IsNullOrEmpty(url)) return NotFound(new { error = "HLS URL bulunamadı" });
            return Ok(new { hlsUrl = url });
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[CamerasController.GetHlsUrl] Veritabanı hatası: ID={Id}", id);
            return StatusCode(500, new { error = "HLS URL alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[CamerasController.GetHlsUrl] Beklenmeyen hata: ID={Id}", id);
            return StatusCode(500, new { error = "HLS URL alınırken hata oluştu" });
        }
    }

    [HttpPost]
    public async Task<ActionResult<Camera>> Create(Camera camera)
    {
        try
        {
            var result = await _service.CreateAsync(camera);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[CamerasController.Create] Veritabanı hatası");
            return StatusCode(500, new { error = "Kamera oluşturulamadı" });
        }
        catch (ArgumentException argEx)
        {
            _logger.LogWarning(argEx, "[CamerasController.Create] Geçersiz parametre");
            return BadRequest(new { error = argEx.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[CamerasController.Create] Beklenmeyen hata");
            return StatusCode(500, new { error = "Kamera oluşturulurken hata oluştu" });
        }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<Camera>> Update(int id, Camera camera)
    {
        try
        {
            var result = await _service.UpdateAsync(id, camera);
            if (result == null) return NotFound(new { error = "Kamera bulunamadı" });
            return Ok(result);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[CamerasController.Update] Veritabanı hatası: ID={Id}", id);
            return StatusCode(500, new { error = "Kamera güncellenemedi" });
        }
        catch (ArgumentException argEx)
        {
            _logger.LogWarning(argEx, "[CamerasController.Update] Geçersiz parametre: ID={Id}", id);
            return BadRequest(new { error = argEx.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[CamerasController.Update] Beklenmeyen hata: ID={Id}", id);
            return StatusCode(500, new { error = "Kamera güncellenirken hata oluştu" });
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(int id)
    {
        try
        {
            var result = await _service.DeleteAsync(id);
            if (!result) return NotFound(new { error = "Kamera bulunamadı" });
            return NoContent();
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[CamerasController.Delete] Veritabanı hatası: ID={Id}", id);
            return StatusCode(500, new { error = "Kamera silinemedi" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[CamerasController.Delete] Beklenmeyen hata: ID={Id}", id);
            return StatusCode(500, new { error = "Kamera silinirken hata oluştu" });
        }
    }
}
