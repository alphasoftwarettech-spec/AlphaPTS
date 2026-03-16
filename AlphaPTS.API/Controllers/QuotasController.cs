using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using AlphaPTS.API.Models;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class QuotasController : ControllerBase
{
    private readonly QuotaService _service;
    private readonly ILogger<QuotasController> _logger;

    public QuotasController(QuotaService service, ILogger<QuotasController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<List<Quota>>> GetAll()
    {
        try
        {
            return Ok(await _service.GetAllAsync());
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[QuotasController.GetAll] Veritabanı hatası");
            return StatusCode(500, new { error = "Kota listesi alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[QuotasController.GetAll] Beklenmeyen hata");
            return StatusCode(500, new { error = "Kota listesi alınırken hata oluştu" });
        }
    }

    [HttpGet("subscriber/{subscriberId}")]
    public async Task<ActionResult<Quota>> GetBySubscriber(int subscriberId)
    {
        try
        {
            var quota = await _service.GetBySubscriberAsync(subscriberId);
            if (quota == null) return NotFound();
            return Ok(quota);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[QuotasController.GetBySubscriber] Veritabanı hatası");
            return StatusCode(500, new { error = "Kota bilgisi alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[QuotasController.GetBySubscriber] Beklenmeyen hata");
            return StatusCode(500, new { error = "Kota bilgisi alınırken hata oluştu" });
        }
    }

    [HttpPost]
    public async Task<ActionResult<Quota>> Create(Quota quota)
    {
        try
        {
            var result = await _service.CreateAsync(quota);
            return CreatedAtAction(nameof(GetBySubscriber), new { subscriberId = result.SubscriberId }, result);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[QuotasController.Create] Veritabanı hatası");
            return StatusCode(500, new { error = "Kota oluşturulamadı" });
        }
        catch (ArgumentException argEx)
        {
            _logger.LogError(argEx, "[QuotasController.Create] Validasyon hatası");
            return BadRequest(new { error = argEx.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[QuotasController.Create] Beklenmeyen hata");
            return StatusCode(500, new { error = "Kota oluşturulurken hata oluştu" });
        }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<Quota>> Update(int id, Quota quota)
    {
        try
        {
            var result = await _service.UpdateAsync(id, quota);
            if (result == null) return NotFound();
            return Ok(result);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[QuotasController.Update] Veritabanı hatası");
            return StatusCode(500, new { error = "Kota güncellenemedi" });
        }
        catch (ArgumentException argEx)
        {
            _logger.LogError(argEx, "[QuotasController.Update] Validasyon hatası");
            return BadRequest(new { error = argEx.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[QuotasController.Update] Beklenmeyen hata");
            return StatusCode(500, new { error = "Kota güncellenirken hata oluştu" });
        }
    }

    [HttpGet("check/{plate}")]
    public async Task<ActionResult> CanEnter(string plate)
    {
        try
        {
            var canEnter = await _service.CanEnterAsync(plate);
            return Ok(new { canEnter });
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[QuotasController.CanEnter] Veritabanı hatası");
            return StatusCode(500, new { error = "Kota kontrolü yapılamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[QuotasController.CanEnter] Beklenmeyen hata");
            return StatusCode(500, new { error = "Kota kontrolü yapılırken hata oluştu" });
        }
    }

    [HttpPost("increment/{plate}")]
    public async Task<ActionResult> IncrementEntry(string plate)
    {
        try
        {
            await _service.IncrementEntryAsync(plate);
            return Ok(new { message = "Giriş sayısı artırıldı" });
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[QuotasController.IncrementEntry] Veritabanı hatası");
            return StatusCode(500, new { error = "Giriş sayısı artırılamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[QuotasController.IncrementEntry] Beklenmeyen hata");
            return StatusCode(500, new { error = "Giriş sayısı artırılırken hata oluştu" });
        }
    }
}
