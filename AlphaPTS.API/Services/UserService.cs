using Microsoft.EntityFrameworkCore;
using AlphaPTS.API.Models;

public class UserService
{
    private readonly AppDbContext _db;
    private readonly AuthService _authService;

    public UserService(AppDbContext db, AuthService authService)
    {
        _db = db;
        _authService = authService;
    }

    public async Task<List<User>> GetAllAsync()
    {
        return await _db.Users.Where(u => u.IsActive).ToListAsync();
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        return await _db.Users.FindAsync(id);
    }

    public async Task<User> CreateAsync(User user)
    {
        user.PasswordHash = _authService.HashPassword(user.PasswordHash);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user;
    }

    public async Task<User?> UpdateAsync(int id, User user)
    {
        var existing = await _db.Users.FindAsync(id);
        if (existing == null) return null;

        existing.FullName = user.FullName;
        existing.Email = user.Email;
        existing.Role = user.Role;
        existing.IsActive = user.IsActive;

        _db.Users.Update(existing);
        await _db.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return false;

        user.IsActive = false;
        _db.Users.Update(user);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ChangePasswordAsync(int id, string oldPassword, string newPassword)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return false;

        var oldHash = _authService.HashPassword(oldPassword);
        if (oldHash != user.PasswordHash) return false;

        user.PasswordHash = _authService.HashPassword(newPassword);
        _db.Users.Update(user);
        await _db.SaveChangesAsync();
        return true;
    }
}
