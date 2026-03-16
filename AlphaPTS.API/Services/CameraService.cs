using Microsoft.EntityFrameworkCore;
using AlphaPTS.API.Models;

public class CameraService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly StreamingService _streamingService;

    public CameraService(AppDbContext db, IConfiguration config, StreamingService streamingService)
    {
        _db = db;
        _config = config;
        _streamingService = streamingService;
    }

    public async Task<List<Camera>> GetAllAsync()
    {
        return await _db.Cameras.Where(c => c.IsActive).ToListAsync();
    }

    public async Task<Camera?> GetByIdAsync(int id)
    {
        return await _db.Cameras.FindAsync(id);
    }

    public async Task<string> GetHlsUrlAsync(int cameraId)
    {
        var camera = await _db.Cameras.FindAsync(cameraId);
        if (camera == null) return "";

        // RTSP URL oluştur
        var rtspUrl = await _streamingService.GetRtspUrl(cameraId, camera.IpAddress, camera.Port, camera.Channel);
        
        // HLS klasörü
        var hlsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "streams", $"cam{camera.Channel}");
        
        // FFmpeg stream başlat
        try
        {
            if (!_streamingService.IsStreamRunning(cameraId))
            {
                await _streamingService.StartHlsStream(cameraId, rtspUrl, hlsPath);
            }
        }
        catch
        {
            // FFmpeg hatası - fallback RTSP URL döndür
            return rtspUrl;
        }

        // HLS URL döndür
        var baseUrl = _config["HlsStreamServer:BaseUrl"] ?? "http://192.168.1.36:5000";
        return $"{baseUrl}/streams/cam{camera.Channel}/stream.m3u8";
    }

    public async Task<List<CameraStreamDto>> GetAllStreamsAsync()
    {
        var baseUrl = _config["HlsStreamServer:BaseUrl"] ?? "http://192.168.1.100:5000";
        var cameras = await _db.Cameras.Where(c => c.IsActive).ToListAsync();
        return cameras.Select(c => new CameraStreamDto
        {
            Id = c.Id,
            Name = c.Name,
            Type = c.Type,
            Location = c.Location,
            HlsUrl = $"{baseUrl}/streams/cam{c.Channel}/stream.m3u8"
        }).ToList();
    }

    public async Task<Camera> CreateAsync(Camera camera)
    {
        _db.Cameras.Add(camera);
        await _db.SaveChangesAsync();
        return camera;
    }

    public async Task<Camera?> UpdateAsync(int id, Camera camera)
    {
        var existing = await _db.Cameras.FindAsync(id);
        if (existing == null) return null;

        existing.Name = camera.Name;
        existing.IpAddress = camera.IpAddress;
        existing.Port = camera.Port;
        existing.Location = camera.Location;
        existing.Type = camera.Type;
        existing.Channel = camera.Channel;

        _db.Cameras.Update(existing);
        await _db.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var camera = await _db.Cameras.FindAsync(id);
        if (camera == null) return false;

        camera.IsActive = false;
        _db.Cameras.Update(camera);
        await _db.SaveChangesAsync();
        return true;
    }
}

public class CameraStreamDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public string Location { get; set; } = "";
    public string HlsUrl { get; set; } = "";
}
