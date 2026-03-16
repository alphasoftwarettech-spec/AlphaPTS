using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using AlphaPTS.API.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SettingsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<SettingsController> _logger;

    public SettingsController(AppDbContext context, ILogger<SettingsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Tüm ayarları getir
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<Setting>>> GetAll()
    {
        try
        {
            var settings = await _context.Settings.Where(s => s.IsActive).ToListAsync();
            return Ok(settings);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "[SettingsController.GetAll] Veritabanı hatası");
            return StatusCode(500, new { error = "Ayarlar listesi alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SettingsController.GetAll] Beklenmeyen hata");
            return StatusCode(500, new { error = "Ayarlar listesi alınamadı" });
        }
    }

    /// <summary>
    /// Kategoriye göre ayarları getir
    /// </summary>
    [HttpGet("category/{category}")]
    public async Task<ActionResult<List<Setting>>> GetByCategory(string category)
    {
        try
        {
            var settings = await _context.Settings
                .Where(s => s.Category == category && s.IsActive)
                .ToListAsync();
            return Ok(settings);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "[SettingsController.GetByCategory] Veritabanı hatası - Kategori: {Category}", category);
            return StatusCode(500, new { error = "Ayarlar listesi alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SettingsController.GetByCategory] Beklenmeyen hata - Kategori: {Category}", category);
            return StatusCode(500, new { error = "Ayarlar listesi alınamadı" });
        }
    }

    /// <summary>
    /// Belirli bir ayarı getir
    /// </summary>
    [HttpGet("{settingKey}")]
    public async Task<ActionResult<Setting>> GetBySetting(string settingKey)
    {
        try
        {
            var setting = await _context.Settings.FirstOrDefaultAsync(s => s.SettingKey == settingKey);
            if (setting == null)
                return NotFound(new { message = "Ayar bulunamadı" });

            return Ok(setting);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "[SettingsController.GetBySetting] Veritabanı hatası - Anahtar: {SettingKey}", settingKey);
            return StatusCode(500, new { error = "Ayar alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SettingsController.GetBySetting] Beklenmeyen hata - Anahtar: {SettingKey}", settingKey);
            return StatusCode(500, new { error = "Ayar alınamadı" });
        }
    }

    /// <summary>
    /// Ayarı güncelle
    /// </summary>
    [HttpPut("{settingKey}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(string settingKey, [FromBody] UpdateSettingRequest request)
    {
        try
        {
            var setting = await _context.Settings.FirstOrDefaultAsync(s => s.SettingKey == settingKey);
            if (setting == null)
                return NotFound(new { message = "Ayar bulunamadı" });

            setting.SettingValue = request.SettingValue;
            setting.UpdatedAt = DateTime.UtcNow;

            _context.Settings.Update(setting);
            await _context.SaveChangesAsync();

            return Ok(setting);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "[SettingsController.Update] Veritabanı güncelleme hatası - Anahtar: {SettingKey}", settingKey);
            return StatusCode(500, new { error = "Ayar güncellenemedi" });
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "[SettingsController.Update] Veritabanı hatası - Anahtar: {SettingKey}", settingKey);
            return StatusCode(500, new { error = "Ayar güncellenemedi" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SettingsController.Update] Beklenmeyen hata - Anahtar: {SettingKey}", settingKey);
            return StatusCode(500, new { error = "Ayar güncellenemedi" });
        }
    }

    /// <summary>
    /// Sistem Bilgisi
    /// </summary>
    [HttpGet("system/info")]
    public async Task<ActionResult<SystemInfoDto>> GetSystemInfo()
    {
        try
        {
            var serverName = await GetSettingValue("ServerName", "AlphaPTS Server");
            var serverVersion = await GetSettingValue("ServerVersion", "1.0.0");
            var imagesPath = await GetSettingValue("ImagesPath", "C:\\AlphaPTS\\Images");
            var databaseName = _context.Database.GetDbConnection().Database;

            return Ok(new SystemInfoDto
            {
                ServerName = serverName,
                ServerVersion = serverVersion,
                DatabaseName = databaseName,
                ImagesPath = imagesPath,
                CurrentTime = DateTime.UtcNow,
                ActiveCameras = await _context.Cameras.CountAsync(c => c.IsActive),
                TotalSubscribers = await _context.Subscribers.CountAsync(),
                TotalAccessLogs = await _context.AccessLogs.CountAsync()
            });
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "[SettingsController.GetSystemInfo] Veritabanı hatası");
            return StatusCode(500, new { error = "Sistem bilgisi alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SettingsController.GetSystemInfo] Beklenmeyen hata");
            return StatusCode(500, new { error = "Sistem bilgisi alınamadı" });
        }
    }

    /// <summary>
    /// Resimlerin sunucu yolunu getir
    /// </summary>
    [HttpGet("images/path")]
    public async Task<ActionResult<ImagesPathDto>> GetImagesPath()
    {
        try
        {
            var imagesPath = await GetSettingValue("ImagesPath", "C:\\AlphaPTS\\Images");
            
            return Ok(new ImagesPathDto
            {
                ImagesPath = imagesPath,
                IsAccessible = Directory.Exists(imagesPath)
            });
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "[SettingsController.GetImagesPath] Veritabanı hatası");
            return StatusCode(500, new { error = "Resim yolu alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SettingsController.GetImagesPath] Beklenmeyen hata");
            return StatusCode(500, new { error = "Resim yolu alınamadı" });
        }
    }

    /// <summary>
    /// Tüm kategorileri getir
    /// </summary>
    [HttpGet("categories")]
    public async Task<ActionResult<List<string>>> GetCategories()
    {
        try
        {
            var categories = await _context.Settings
                .Where(s => s.IsActive)
                .Select(s => s.Category)
                .Distinct()
                .ToListAsync();

            return Ok(categories);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "[SettingsController.GetCategories] Veritabanı hatası");
            return StatusCode(500, new { error = "Kategoriler alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SettingsController.GetCategories] Beklenmeyen hata");
            return StatusCode(500, new { error = "Kategoriler alınamadı" });
        }
    }

    // Helper method
    private async Task<string> GetSettingValue(string key, string defaultValue = "")
    {
        var setting = await _context.Settings.FirstOrDefaultAsync(s => s.SettingKey == key);
        return setting?.SettingValue ?? defaultValue;
    }
}

// DTOs
public class UpdateSettingRequest
{
    public string SettingValue { get; set; } = string.Empty;
}

public class SystemInfoDto
{
    public string ServerName { get; set; } = string.Empty;
    public string ServerVersion { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
    public string ImagesPath { get; set; } = string.Empty;
    public System.DateTime CurrentTime { get; set; }
    public int ActiveCameras { get; set; }
    public int TotalSubscribers { get; set; }
    public int TotalAccessLogs { get; set; }
}

public class ImagesPathDto
{
    public string ImagesPath { get; set; } = string.Empty;
    public bool IsAccessible { get; set; }
}
