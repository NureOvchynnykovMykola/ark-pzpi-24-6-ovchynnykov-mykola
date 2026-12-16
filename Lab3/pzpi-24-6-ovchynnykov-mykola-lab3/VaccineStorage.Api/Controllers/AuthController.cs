using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Models;

namespace VaccineStorage.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly VaccineDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IConfiguration _configuration;

    public AuthController(
        VaccineDbContext db,
        IPasswordHasher<User> hasher,
        IConfiguration configuration)
    {
        _db = db;
        _hasher = hasher;
        _configuration = configuration;
    }

    public record LoginDto(string Email, string Password);

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Email == email);

        if (user == null || user.IsBlocked ||
            _hasher.VerifyHashedPassword(
                user, user.PasswordHash, dto.Password)
                == PasswordVerificationResult.Failed)
        {
            return Unauthorized(
                "Некоректні облікові дані або доступ заблоковано.");
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier,
                user.UserId.ToString()),

            new Claim(ClaimTypes.Email, user.Email),

            new Claim(ClaimTypes.Role, user.Role)
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(
                _configuration["Jwt:Key"]!));

        var credentials = new SigningCredentials(
            key, SecurityAlgorithms.HmacSha256);

        var expires = DateTime.UtcNow.AddHours(1);

        var token = new JwtSecurityToken(
            issuer: "VaccineStorage",
            audience: "VaccineStorageClient",
            claims: claims,
            expires: expires,
            signingCredentials: credentials);

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user.UserId,
            Action = "Login",
            Entity = "User",
            EntityId = user.UserId.ToString(),
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();

        return Ok(new
        {
            token = new JwtSecurityTokenHandler()
                .WriteToken(token),
            userId = user.UserId,
            role = user.Role,
            expiresAt = expires
        });
    }
}