using Microsoft.EntityFrameworkCore;
using AlphaPTS.API.Models;

public class ReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<AccessLog>> GetAccessLogsAsync(DateTime startDate, DateTime endDate, string? plateNumber = null)
    {
        var query = _db.AccessLogs
            .Where(al => al.EventTime >= startDate && al.EventTime <= endDate);

        if (!string.IsNullOrEmpty(plateNumber))
            query = query.Where(al => al.PlateNumber == plateNumber.ToUpper());

        return await query.OrderByDescending(al => al.EventTime).ToListAsync();
    }

    public async Task<List<AccessLog>> GetSubscriberHistoryAsync(int subscriberId)
    {
        var subscriber = await _db.Subscribers.FindAsync(subscriberId);
        if (subscriber == null) return new();

        return await _db.AccessLogs
            .Where(al => al.PlateNumber == subscriber.PlateNumber.ToUpper())
            .OrderByDescending(al => al.EventTime)
            .Take(100)
            .ToListAsync();
    }

    public async Task<DailyStats> GetDailyStatsAsync(DateTime date)
    {
        var startOfDay = date.Date;
        var endOfDay = startOfDay.AddDays(1);

        var logs = await _db.AccessLogs
            .Where(al => al.EventTime >= startOfDay && al.EventTime < endOfDay)
            .ToListAsync();

        return new DailyStats
        {
            Date = date.Date,
            TotalEntries = logs.Count(l => l.Direction == "▼" || l.Direction == "Entry"),
            TotalExits = logs.Count(l => l.Direction == "▲" || l.Direction == "Exit"),
            UniqueVehicles = logs.Select(l => l.PlateNumber).Distinct().Count(),
            SubscriberEntries = logs.Count(l => l.SubscriberId.HasValue && (l.Direction == "▼" || l.Direction == "Entry")),
            UnknownVehicles = logs.Count(l => !l.SubscriberId.HasValue)
        };
    }
}

public class DailyStats
{
    public DateTime Date { get; set; }
    public int TotalEntries { get; set; }
    public int TotalExits { get; set; }
    public int UniqueVehicles { get; set; }
    public int SubscriberEntries { get; set; }
    public int UnknownVehicles { get; set; }
}
