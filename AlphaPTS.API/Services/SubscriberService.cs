using Microsoft.EntityFrameworkCore;
using AlphaPTS.API.Models;

public class SubscriberService
{
    private readonly AppDbContext _db;

    public SubscriberService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Subscriber>> GetAllAsync()
    {
        return await _db.Subscribers.Where(s => s.IsActive).ToListAsync();
    }

    public async Task<Subscriber?> GetByIdAsync(int id)
    {
        return await _db.Subscribers.FindAsync(id);
    }

    public async Task<Subscriber?> GetByPlateAsync(string plate)
    {
        return await _db.Subscribers.FirstOrDefaultAsync(s => s.PlateNumber == plate.ToUpper());
    }

    public async Task<Subscriber> CreateAsync(Subscriber subscriber)
    {
        subscriber.PlateNumber = subscriber.PlateNumber.ToUpper();
        _db.Subscribers.Add(subscriber);
        await _db.SaveChangesAsync();
        return subscriber;
    }

    public async Task<Subscriber?> UpdateAsync(int id, Subscriber subscriber)
    {
        var existing = await _db.Subscribers.FindAsync(id);
        if (existing == null) return null;

        existing.OwnerName = subscriber.OwnerName;
        existing.OwnerSurname = subscriber.OwnerSurname;
        existing.PhoneNumber = subscriber.PhoneNumber;
        existing.VehicleBrand = subscriber.VehicleBrand;
        existing.VehicleModel = subscriber.VehicleModel;
        existing.VehicleColor = subscriber.VehicleColor;
        existing.Block = subscriber.Block;
        existing.Apartment = subscriber.Apartment;
        existing.Gender = subscriber.Gender;
        existing.Notes = subscriber.Notes;
        existing.UpdatedAt = DateTime.Now;

        _db.Subscribers.Update(existing);
        await _db.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var subscriber = await _db.Subscribers.FindAsync(id);
        if (subscriber == null) return false;

        subscriber.IsActive = false;
        _db.Subscribers.Update(subscriber);
        await _db.SaveChangesAsync();
        return true;
    }
}
