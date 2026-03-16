using System.Diagnostics;
using System.IO;

public class StreamingService
{
    private readonly IConfiguration _config;
    private readonly ILogger<StreamingService> _logger;
    private Dictionary<int, Process> _ffmpegProcesses = new();

    public StreamingService(IConfiguration config, ILogger<StreamingService> logger)
    {
        _config = config;
        _logger = logger;
        
        // Cleanup processes on shutdown
        AppDomain.CurrentDomain.ProcessExit += OnProcessExit;
    }

    public Task<string> GetRtspUrl(int cameraId, string cameraIp, int cameraPort, int channel)
    {
        // Dahua RTSP format: rtsp://ip:port/cam/realmonitor?channel=1&subtype=0
        return Task.FromResult($"rtsp://admin:12345@{cameraIp}:{cameraPort}/cam/realmonitor?channel={channel}&subtype=0");
    }

    public async Task StartHlsStream(int cameraId, string rtspUrl, string outputPath)
    {
        try
        {
            // Eğer zaten çalışıyorsa durdur
            if (_ffmpegProcesses.ContainsKey(cameraId))
            {
                await StopHlsStream(cameraId);
                await Task.Delay(1000); // 1 saniye bekle
            }

            // Klasör oluştur
            Directory.CreateDirectory(outputPath);

            // FFmpeg çalıştır
            var processInfo = new ProcessStartInfo
            {
                FileName = "ffmpeg",
                Arguments = $@"
                    -rtsp_transport tcp
                    -i ""{rtspUrl}""
                    -c:v libx264
                    -preset ultrafast
                    -g 30
                    -sc_threshold 0
                    -format hls
                    -hls_time 2
                    -hls_list_size 3
                    -hls_flags delete_segments
                    -fflags nobuffer
                    ""{Path.Combine(outputPath, "stream.m3u8")}""
                ",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            var process = new Process { StartInfo = processInfo };
            process.Start();

            _ffmpegProcesses[cameraId] = process;
            _logger.LogInformation($"Started HLS stream for camera {cameraId}");

            // Error output'u oku (async)
            _ = process.StandardError.ReadToEndAsync().ContinueWith(t =>
            {
                if (!t.IsFaulted)
                    _logger.LogError($"FFmpeg Error (Camera {cameraId}): {t.Result}");
            });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError($"Invalid operation starting HLS stream for camera {cameraId}: {ex.Message}");
            throw;
        }
        catch (IOException ex)
        {
            _logger.LogError($"I/O error starting HLS stream for camera {cameraId}: {ex.Message}");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Unexpected error starting HLS stream for camera {cameraId}: {ex.Message}");
            throw;
        }
    }

    public Task StopHlsStream(int cameraId)
    {
        try
        {
            if (_ffmpegProcesses.ContainsKey(cameraId))
            {
                var process = _ffmpegProcesses[cameraId];
                process.Kill();
                process.WaitForExit(5000);
                _ffmpegProcesses.Remove(cameraId);
                _logger.LogInformation($"Stopped HLS stream for camera {cameraId}");
            }
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError($"Invalid operation stopping HLS stream for camera {cameraId}: {ex.Message}");
        }
        catch (TimeoutException ex)
        {
            _logger.LogError($"Timeout stopping HLS stream for camera {cameraId}: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError($"Unexpected error stopping HLS stream for camera {cameraId}: {ex.Message}");
        }
        return Task.CompletedTask;
    }

    public bool IsStreamRunning(int cameraId)
    {
        if (!_ffmpegProcesses.ContainsKey(cameraId))
            return false;

        var process = _ffmpegProcesses[cameraId];
        return process != null && !process.HasExited;
    }

    private void OnProcessExit(object? sender, EventArgs e)
    {
        // Tüm stream'leri durdur
        var cameraIds = _ffmpegProcesses.Keys.ToList();
        foreach (var cameraId in cameraIds)
        {
            StopHlsStream(cameraId).Wait(1000);
        }
    }
}
