using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Models;
using System.Text.Json;

namespace VaccineStorage.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly VaccineDbContext _db;
    private readonly IPasswordHasher<User> _hasher;

    public UsersController(
        VaccineDbContext db,
        IPasswordHasher<User> hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public record CreateUserDto(
        string Email,
        string Password,
        string FullName,
        string Role);

    public record UpdateRoleDto(string Role);

    public record UpdateBlockedDto(bool IsBlocked);

    // Перегляд користувачів
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var users = await _db.Users
            .AsNoTracking()
            .OrderBy(u => u.UserId)
            .ToListAsync();

        return Ok(users.Select(ToDto));
    }

    // Створення користувача
    [HttpPost]
    public async Task<IActionResult> Create(CreateUserDto dto)
    {
        if (!IsValidRole(dto.Role))
            return BadRequest("Некоректна роль.");

        if (string.IsNullOrWhiteSpace(dto.Email) ||
            string.IsNullOrWhiteSpace(dto.FullName))
            return BadRequest("Заповніть обов'язкові поля.");

        if (string.IsNullOrWhiteSpace(dto.Password) ||
            dto.Password.Length < 12)
            return BadRequest(
                "Пароль має містити щонайменше 12 символів.");

        var email = dto.Email.Trim().ToLowerInvariant();

        if (await _db.Users.AnyAsync(u => u.Email == email))
            return Conflict("Користувач вже існує.");

        var user = new User
        {
            Email = email,
            FullName = dto.FullName.Trim(),
            Role = dto.Role,
            Locale = "uk-UA",
            TimeZone = "Europe/Kyiv",
            TemperatureUnit = 'C',
            IsBlocked = false,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash =
            _hasher.HashPassword(user, dto.Password);

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        AddAudit("CreateUser", user.UserId, user.Role);
        await _db.SaveChangesAsync();

        await transaction.CommitAsync();

        return StatusCode(201, ToDto(user));
    }

    // Зміна ролі
    [HttpPatch("{id:int}/role")]
    public async Task<IActionResult> UpdateRole(
        int id, UpdateRoleDto dto)
    {
        if (!IsValidRole(dto.Role))
            return BadRequest("Некоректна роль.");

        if (id == CurrentUserId)
            return BadRequest("Не можна змінювати власну роль.");

        var user = await _db.Users.FindAsync(id);

        if (user == null)
            return NotFound("Користувача не знайдено.");

        var oldRole = user.Role;
        user.Role = dto.Role;

        AddAudit("ChangeRole", id,
            $"{oldRole} -> {dto.Role}");

        await _db.SaveChangesAsync();

        return Ok(ToDto(user));
    }

    // Блокування та розблокування
    [HttpPatch("{id:int}/blocked")]
    public async Task<IActionResult> UpdateBlocked(
        int id, UpdateBlockedDto dto)
    {
        if (id == CurrentUserId)
            return BadRequest("Не можна блокувати себе.");

        var user = await _db.Users.FindAsync(id);

        if (user == null)
            return NotFound("Користувача не знайдено.");

        user.IsBlocked = dto.IsBlocked;

        AddAudit(
            dto.IsBlocked ? "BlockUser" : "UnblockUser",
            id);

        await _db.SaveChangesAsync();

        return Ok(ToDto(user));
    }

    private int CurrentUserId =>
        int.Parse(User.FindFirstValue(
            ClaimTypes.NameIdentifier)!);

    private static bool IsValidRole(string role) =>
        role is "Admin" or "Operator" or "MedicalWorker";

    private void AddAudit(
        string action, int entityId, string? details = null)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = CurrentUserId,
            Action = action,
            Entity = "User",
            EntityId = entityId.ToString(),
            Details = details == null ? null : JsonSerializer.Serialize(new { message = details }),
            CreatedAt = DateTime.UtcNow
        });
    }

    private static object ToDto(User user) => new
    {
        user.UserId,
        user.Email,
        user.FullName,
        user.Role,
        user.IsBlocked,
        user.FacilityId,
        user.Locale,
        user.TimeZone,
        user.TemperatureUnit,
        user.CreatedAt
    };
}