using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using AlphaPTS.API.Models;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(AuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(AuthRequest request)
    {
        try
        {
            if (string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password))
                return BadRequest(new { error = "Username ve password gerekli" });

            var result = await _authService.LoginAsync(request);
            if (result == null)
                return Unauthorized(new { error = "Kullanıcı adı veya şifre hatalı" });

            return Ok(result);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[AuthController.Login] Veritabanı hatası");
            return StatusCode(500, new { error = "Veritabanı bağlantı hatası" });
        }
        catch (InvalidOperationException opEx)
        {
            _logger.LogError(opEx, "[AuthController.Login] İşlem hatası");
            return StatusCode(500, new { error = "Kimlik doğrulama servisi hatası" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[AuthController.Login] Beklenmeyen hata");
            return StatusCode(500, new { error = "Giriş işlemi sırasında hata oluştu" });
        }
    }
}
