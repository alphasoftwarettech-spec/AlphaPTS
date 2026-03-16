using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using AlphaPTS.API.Models;
using System.Linq;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PlateMatchingController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<PlateMatchingController> _logger;

    public PlateMatchingController(AppDbContext context, ILogger<PlateMatchingController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Plaka numarasını TabloAbone'de arar ve AboneID ile eşleştirmeyi yapar
    /// POST /api/platematching/match-plate
    /// Body: { "plateNumber": "34NZ3043" }
    /// </summary>
    [HttpPost("match-plate")]
    public async Task<ActionResult> MatchPlateToSubscriber([FromBody] MatchPlateRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request?.PlateNumber))
            {
                return BadRequest(new { error = "Plaka numarası gerekli" });
            }

            var cleanPlate = request.PlateNumber.ToUpper().Trim();

            // Abone tablosunda plakayı ara
            var subscriber = await _context.Subscribers
                .FirstOrDefaultAsync(s => s.PlateNumber == cleanPlate && s.IsActive);

            if (subscriber == null)
            {
                _logger.LogWarning("[PlateMatching.MatchPlate] Plaka bulunamadı: {Plate}", cleanPlate);
                return NotFound(new 
                { 
                    error = "Bu plakaya ait abone kaydı bulunamadı",
                    plateNumber = cleanPlate
                });
            }

            // TabloGecis içinde bu plakaya ait tüm NULL AboneID'leri güncelle
            var updateCount = await _context.Database.ExecuteSqlRawAsync(
                "UPDATE TabloGecis SET AboneID = @AboneId " +
                "WHERE Plaka = @Plate AND AboneID IS NULL",
                new[] {
                    new SqlParameter("@AboneId", subscriber.Id),
                    new SqlParameter("@Plate", cleanPlate)
                }
            );

            _logger.LogInformation("[PlateMatching.MatchPlate] Plaka eşleştirildi: {Plate} -> AboneID: {AboneId}, Güncellenen satırlar: {Count}",
                cleanPlate, subscriber.Id, updateCount);

            return Ok(new
            {
                success = true,
                message = $"Plaka '{cleanPlate}' abone '{subscriber.OwnerName} {subscriber.OwnerSurname}' ile eşleştirildi",
                subscriber = new
                {
                    id = subscriber.Id,
                    plateNumber = subscriber.PlateNumber,
                    ownerName = subscriber.OwnerName,
                    ownerSurname = subscriber.OwnerSurname,
                    phoneNumber = subscriber.PhoneNumber,
                    vehicle = $"{subscriber.VehicleBrand} {subscriber.VehicleModel} ({subscriber.VehicleColor})",
                    location = $"{subscriber.Block}/{subscriber.Apartment}"
                },
                updatedAccessLogs = updateCount
            });
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[PlateMatching.MatchPlate] Veritabanı hatası");
            return StatusCode(500, new { error = "Veritabanı işlemi başarısız oldu" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[PlateMatching.MatchPlate] Beklenmeyen hata");
            return StatusCode(500, new { error = "Plaka eşleştirme işlemi sırasında hata oluştu" });
        }
    }

    /// <summary>
    /// Eşleşmeyen tüm plakaları eşleştirmeye çalış
    /// POST /api/platematching/match-all-unmatched
    /// </summary>
    [HttpPost("match-all-unmatched")]
    public async Task<ActionResult> MatchAllUnmatchedPlates()
    {
        try
        {
            // NULL AboneID'li plakaları bul
            var unmatchedPlates = await _context.AccessLogs
                .Where(al => al.SubscriberId == null)
                .Select(al => al.PlateNumber)
                .Distinct()
                .ToListAsync();

            if (!unmatchedPlates.Any())
            {
                return Ok(new
                {
                    success = true,
                    message = "Eşleşmeyen plaka yok",
                    totalMatched = 0,
                    totalFailed = 0
                });
            }

            int totalMatched = 0;
            int totalFailed = 0;

            foreach (var plate in unmatchedPlates)
            {
                var subscriber = await _context.Subscribers
                    .FirstOrDefaultAsync(s => s.PlateNumber == plate && s.IsActive);

                if (subscriber != null)
                {
                    var updateCount = await _context.Database.ExecuteSqlRawAsync(
                        "UPDATE TabloGecis SET AboneID = @AboneId WHERE Plaka = @Plate AND AboneID IS NULL",
                        new[] {
                            new SqlParameter("@AboneId", subscriber.Id),
                            new SqlParameter("@Plate", plate)
                        }
                    );
                    totalMatched += updateCount;
                }
                else
                {
                    totalFailed++;
                }
            }

            _logger.LogInformation("[PlateMatching.MatchAllUnmatched] Toplu eşleştirme: {TotalMatched} eşleştirdi, {TotalFailed} başarısız",
                totalMatched, totalFailed);

            return Ok(new
            {
                success = true,
                message = $"{totalMatched} geçiş kaydı eşleştirildi, {totalFailed} plaka abone kaydı olmadan kaldı",
                totalMatched = totalMatched,
                totalFailed = totalFailed,
                processedPlates = unmatchedPlates.Count
            });
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[PlateMatching.MatchAllUnmatched] Veritabanı hatası");
            return StatusCode(500, new { error = "Veritabanı işlemi başarısız oldu" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[PlateMatching.MatchAllUnmatched] Beklenmeyen hata");
            return StatusCode(500, new { error = "Toplu eşleştirme sırasında hata oluştu" });
        }
    }

    /// <summary>
    /// Eşleştirme durumunun istatistiklerini al
    /// GET /api/platematching/status
    /// </summary>
    [HttpGet("status")]
    public async Task<ActionResult> GetMatchingStatus()
    {
        try
        {
            var totalLogs = await _context.AccessLogs.CountAsync();
            var matchedLogs = await _context.AccessLogs.CountAsync(al => al.SubscriberId != null);
            var unmatchedLogs = totalLogs - matchedLogs;

            var totalSubscribers = await _context.Subscribers.CountAsync(s => s.IsActive);
            var subscribersWithLogs = await _context.Subscribers
                .Where(s => s.IsActive && s.AccessLogs.Any())
                .CountAsync();

            var unmatchedPlates = await _context.AccessLogs
                .Where(al => al.SubscriberId == null)
                .Select(al => al.PlateNumber)
                .Distinct()
                .CountAsync();

            var matchingPercentage = totalLogs > 0 
                ? Math.Round((matchedLogs * 100.0 / totalLogs), 2) 
                : 0;

            return Ok(new
            {
                statistics = new
                {
                    totalAccessLogs = totalLogs,
                    matchedAccessLogs = matchedLogs,
                    unmatchedAccessLogs = unmatchedLogs,
                    matchingPercentage = matchingPercentage,
                    totalSubscribers = totalSubscribers,
                    subscribersWithAccessLogs = subscribersWithLogs,
                    unmatchedPlateCount = unmatchedPlates
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[PlateMatching.Status] Hata");
            return StatusCode(500, new { error = "Durum bilgisi alınırken hata oluştu" });
        }
    }

    /// <summary>
    /// Eşleşmeyen plakaları listele
    /// GET /api/platematching/unmatched-plates
    /// </summary>
    [HttpGet("unmatched-plates")]
    public async Task<ActionResult> GetUnmatchedPlates()
    {
        try
        {
            var unmatchedPlates = await _context.AccessLogs
                .Where(al => al.SubscriberId == null)
                .GroupBy(al => al.PlateNumber)
                .Select(g => new
                {
                    plateNumber = g.Key,
                    occurrenceCount = g.Count(),
                    lastSeen = g.Max(al => al.EventTime)
                })
                .OrderByDescending(x => x.occurrenceCount)
                .ToListAsync();

            return Ok(new
            {
                count = unmatchedPlates.Count,
                unmatched = unmatchedPlates
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[PlateMatching.UnmatchedPlates] Hata");
            return StatusCode(500, new { error = "Eşleşmeyen plakalar listelenirken hata oluştu" });
        }
    }
}

public class MatchPlateRequest
{
    public string? PlateNumber { get; set; }
}
