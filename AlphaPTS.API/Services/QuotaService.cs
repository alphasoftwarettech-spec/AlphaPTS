using Microsoft.EntityFrameworkCore;
using AlphaPTS.API.Models;

public class QuotaService
{
    private readonly AppDbContext _db;

    public QuotaService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Quota>> GetAllAsync()
    {
        return await _db.Quotas.ToListAsync();
    }

    public async Task<Quota?> GetBySubscriberAsync(int subscriberId)
    {
        return await _db.Quotas.FirstOrDefaultAsync(q => q.SubscriberId == subscriberId);
    }

    public async Task<Quota> CreateAsync(Quota quota)
    {
        _db.Quotas.Add(quota);
        await _db.SaveChangesAsync();
        return quota;
    }

    public async Task<Quota?> UpdateAsync(int id, Quota quota)
    {
        var existing = await _db.Quotas.FindAsync(id);
        if (existing == null) return null;

        existing.MonthlyEntries = quota.MonthlyEntries;
        existing.CurrentEntries = quota.CurrentEntries;
        existing.IsUnlimited = quota.IsUnlimited;
        existing.QuotaResetDate = quota.QuotaResetDate;

        _db.Quotas.Update(existing);
        await _db.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> CanEnterAsync(string plateNumber)
    {
        var quota = await _db.Quotas
            .FirstOrDefaultAsync(q => q.PlateNumber == plateNumber.ToUpper());

        if (quota == null) return true; // Kota yok = sınırsız
        if (quota.IsUnlimited) return true;

        // Reset quota if month passed
        if (DateTime.Now > quota.QuotaResetDate)
        {
            quota.CurrentEntries = 0;
            quota.QuotaResetDate = DateTime.Now.AddMonths(1);
            _db.Quotas.Update(quota);
            await _db.SaveChangesAsync();
        }

        return quota.CurrentEntries < quota.MonthlyEntries;
    }

    public async Task<bool> IncrementEntryAsync(string plateNumber)
    {
        var quota = await _db.Quotas
            .FirstOrDefaultAsync(q => q.PlateNumber == plateNumber.ToUpper());

        if (quota == null) return true;

        quota.CurrentEntries++;
        _db.Quotas.Update(quota);
        await _db.SaveChangesAsync();
        return true;
    }
}
