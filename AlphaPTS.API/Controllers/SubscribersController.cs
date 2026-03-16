using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using AlphaPTS.API.Models;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SubscribersController : ControllerBase
{
    private readonly SubscriberService _service;
    private readonly ILogger<SubscribersController> _logger;

    public SubscribersController(SubscriberService service, ILogger<SubscribersController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<List<Subscriber>>> GetAll()
    {
        try
        {
            return Ok(await _service.GetAllAsync());
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[SubscribersController.GetAll] Veritabanı hatası");
            return StatusCode(500, new { error = "Abone listesi alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SubscribersController.GetAll] Beklenmeyen hata");
            return StatusCode(500, new { error = "Abone listesi alınırken hata oluştu" });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Subscriber>> GetById(int id)
    {
        try
        {
            var subscriber = await _service.GetByIdAsync(id);
            if (subscriber == null) return NotFound(new { error = "Abone bulunamadı" });
            return Ok(subscriber);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[SubscribersController.GetById] Veritabanı hatası: ID={Id}", id);
            return StatusCode(500, new { error = "Abone bilgisi alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SubscribersController.GetById] Beklenmeyen hata: ID={Id}", id);
            return StatusCode(500, new { error = "Abone bilgisi alınırken hata oluştu" });
        }
    }

    [HttpGet("plate/{plate}")]
    public async Task<ActionResult<Subscriber>> GetByPlate(string plate)
    {
        try
        {
            var subscriber = await _service.GetByPlateAsync(plate);
            if (subscriber == null) return NotFound(new { error = "Plakaya ait abone bulunamadı" });
            return Ok(subscriber);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[SubscribersController.GetByPlate] Veritabanı hatası: Plate={Plate}", plate);
            return StatusCode(500, new { error = "Abone bilgisi alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SubscribersController.GetByPlate] Beklenmeyen hata: Plate={Plate}", plate);
            return StatusCode(500, new { error = "Abone bilgisi alınırken hata oluştu" });
        }
    }

    [HttpPost]
    public async Task<ActionResult<Subscriber>> Create(Subscriber subscriber)
    {
        try
        {
            var result = await _service.CreateAsync(subscriber);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[SubscribersController.Create] Veritabanı hatası");
            return StatusCode(500, new { error = "Abone oluşturulamadı" });
        }
        catch (ArgumentException argEx)
        {
            _logger.LogWarning(argEx, "[SubscribersController.Create] Geçersiz parametre");
            return BadRequest(new { error = argEx.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SubscribersController.Create] Beklenmeyen hata");
            return StatusCode(500, new { error = "Abone oluşturulurken hata oluştu" });
        }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<Subscriber>> Update(int id, Subscriber subscriber)
    {
        try
        {
            var result = await _service.UpdateAsync(id, subscriber);
            if (result == null) return NotFound(new { error = "Abone bulunamadı" });
            return Ok(result);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[SubscribersController.Update] Veritabanı hatası: ID={Id}", id);
            return StatusCode(500, new { error = "Abone güncellenemedi" });
        }
        catch (ArgumentException argEx)
        {
            _logger.LogWarning(argEx, "[SubscribersController.Update] Geçersiz parametre: ID={Id}", id);
            return BadRequest(new { error = argEx.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SubscribersController.Update] Beklenmeyen hata: ID={Id}", id);
            return StatusCode(500, new { error = "Abone güncellenirken hata oluştu" });
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(int id)
    {
        try
        {
            var result = await _service.DeleteAsync(id);
            if (!result) return NotFound(new { error = "Abone bulunamadı" });
            return NoContent();
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[SubscribersController.Delete] Veritabanı hatası: ID={Id}", id);
            return StatusCode(500, new { error = "Abone silinemedi" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SubscribersController.Delete] Beklenmeyen hata: ID={Id}", id);
            return StatusCode(500, new { error = "Abone silinirken hata oluştu" });
        }
    }
}
