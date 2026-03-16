using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using AlphaPTS.API.Models;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly ReportService _service;
    private readonly ILogger<ReportsController> _logger;

    public ReportsController(ReportService service, ILogger<ReportsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet("access-logs")]
    public async Task<ActionResult<List<AccessLog>>> GetAccessLogs(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] string? plate = null)
    {
        try
        {
            var logs = await _service.GetAccessLogsAsync(startDate, endDate, plate);
            return Ok(logs);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[ReportsController.GetAccessLogs] Veritabanı hatası");
            return StatusCode(500, new { error = "Erişim logları alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[ReportsController.GetAccessLogs] Beklenmeyen hata");
            return StatusCode(500, new { error = "Erişim logları alınırken hata oluştu" });
        }
    }

    [HttpGet("subscriber/{subscriberId}")]
    public async Task<ActionResult<List<AccessLog>>> GetSubscriberHistory(int subscriberId)
    {
        try
        {
            var logs = await _service.GetSubscriberHistoryAsync(subscriberId);
            return Ok(logs);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[ReportsController.GetSubscriberHistory] Veritabanı hatası");
            return StatusCode(500, new { error = "Abone geçmişi alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[ReportsController.GetSubscriberHistory] Beklenmeyen hata");
            return StatusCode(500, new { error = "Abone geçmişi alınırken hata oluştu" });
        }
    }

    [HttpGet("daily-stats")]
    public async Task<ActionResult<DailyStats>> GetDailyStats([FromQuery] DateTime date)
    {
        try
        {
            var stats = await _service.GetDailyStatsAsync(date);
            return Ok(stats);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[ReportsController.GetDailyStats] Veritabanı hatası");
            return StatusCode(500, new { error = "Günlük istatistikler alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[ReportsController.GetDailyStats] Beklenmeyen hata");
            return StatusCode(500, new { error = "Günlük istatistikler alınırken hata oluştu" });
        }
    }
}
