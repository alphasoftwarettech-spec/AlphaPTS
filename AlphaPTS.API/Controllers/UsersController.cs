using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using AlphaPTS.API.Models;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly UserService _service;
    private readonly ILogger<UsersController> _logger;

    public UsersController(UserService service, ILogger<UsersController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<List<User>>> GetAll()
    {
        try
        {
            return Ok(await _service.GetAllAsync());
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[UsersController.GetAll] Veritabanı hatası");
            return StatusCode(500, new { error = "Kullanıcı listesi alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[UsersController.GetAll] Beklenmeyen hata");
            return StatusCode(500, new { error = "Kullanıcı listesi alınırken hata oluştu" });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<User>> GetById(int id)
    {
        try
        {
            var user = await _service.GetByIdAsync(id);
            if (user == null) return NotFound();
            return Ok(user);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[UsersController.GetById] Veritabanı hatası");
            return StatusCode(500, new { error = "Kullanıcı bilgisi alınamadı" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[UsersController.GetById] Beklenmeyen hata");
            return StatusCode(500, new { error = "Kullanıcı bilgisi alınırken hata oluştu" });
        }
    }

    [HttpPost]
    public async Task<ActionResult<User>> Create(User user)
    {
        try
        {
            var result = await _service.CreateAsync(user);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[UsersController.Create] Veritabanı hatası");
            return StatusCode(500, new { error = "Kullanıcı oluşturulamadı" });
        }
        catch (ArgumentException argEx)
        {
            _logger.LogError(argEx, "[UsersController.Create] Validasyon hatası");
            return BadRequest(new { error = argEx.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[UsersController.Create] Beklenmeyen hata");
            return StatusCode(500, new { error = "Kullanıcı oluşturulurken hata oluştu" });
        }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<User>> Update(int id, User user)
    {
        try
        {
            var result = await _service.UpdateAsync(id, user);
            if (result == null) return NotFound();
            return Ok(result);
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[UsersController.Update] Veritabanı hatası");
            return StatusCode(500, new { error = "Kullanıcı güncellenemedi" });
        }
        catch (ArgumentException argEx)
        {
            _logger.LogError(argEx, "[UsersController.Update] Validasyon hatası");
            return BadRequest(new { error = argEx.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[UsersController.Update] Beklenmeyen hata");
            return StatusCode(500, new { error = "Kullanıcı güncellenirken hata oluştu" });
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(int id)
    {
        try
        {
            var result = await _service.DeleteAsync(id);
            if (!result) return NotFound();
            return NoContent();
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[UsersController.Delete] Veritabanı hatası");
            return StatusCode(500, new { error = "Kullanıcı silinemedi" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[UsersController.Delete] Beklenmeyen hata");
            return StatusCode(500, new { error = "Kullanıcı silinirken hata oluştu" });
        }
    }

    [HttpPost("{id}/change-password")]
    public async Task<ActionResult> ChangePassword(int id, ChangePasswordRequest request)
    {
        try
        {
            var result = await _service.ChangePasswordAsync(id, request.OldPassword, request.NewPassword);
            if (!result) return BadRequest(new { error = "Eski şifre hatalı" });
            return Ok(new { message = "Şifre başarıyla değiştirildi" });
        }
        catch (SqlException sqlEx)
        {
            _logger.LogError(sqlEx, "[UsersController.ChangePassword] Veritabanı hatası");
            return StatusCode(500, new { error = "Şifre değiştirilemedi" });
        }
        catch (ArgumentException argEx)
        {
            _logger.LogError(argEx, "[UsersController.ChangePassword] Validasyon hatası");
            return BadRequest(new { error = argEx.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[UsersController.ChangePassword] Beklenmeyen hata");
            return StatusCode(500, new { error = "Şifre değiştirilirken hata oluştu" });
        }
    }
}

public class ChangePasswordRequest
{
    public string OldPassword { get; set; } = "";
    public string NewPassword { get; set; } = "";
}
