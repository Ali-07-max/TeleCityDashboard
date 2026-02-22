using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;
using TeleCity.Infrastructure.Data;

namespace TeleCity.Infrastructure.Services;

public class UserService : IUserService
{
    private readonly TeleCityDbContext _ctx;
    private readonly ILogger<UserService> _logger;

    public UserService(TeleCityDbContext ctx, ILogger<UserService> logger)
    {
        _ctx = ctx;
        _logger = logger;
    }

    public async Task<User?> AuthenticateAsync(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return null;

        var user = await _ctx.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == username.Trim() && u.IsActive);

        if (user == null) return null;

        return PasswordHasher.Verify(password, user.PasswordHash) ? user : null;
    }

    public async Task<User> CreateUserAsync(string username, string password, UserRole role, int createdBy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(username);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        if (password.Length < 6)
            throw new ArgumentException("Passwort muss mindestens 6 Zeichen lang sein.", nameof(password));

        username = username.Trim();

        bool exists = await _ctx.Users.AnyAsync(u => u.Username == username);
        if (exists)
            throw new InvalidOperationException($"Benutzername '{username}' ist bereits vergeben.");

        var user = new User
        {
            Username     = username,
            PasswordHash = PasswordHasher.Hash(password),
            Role         = role,
            IsActive     = true,
            CreatedAt    = DateTime.UtcNow
        };

        _ctx.Users.Add(user);
        await _ctx.SaveChangesAsync();

        _logger.LogInformation("User created: {Username} ({Role}) by userId={CreatedBy}", username, role, createdBy);
        return user;
    }

    public async Task UpdateUserAsync(int userId, string? newUsername, string? newPassword, bool? isActive, int updatedBy)
    {
        var user = await _ctx.Users.FindAsync(userId)
            ?? throw new InvalidOperationException($"Benutzer {userId} nicht gefunden.");

        if (!string.IsNullOrWhiteSpace(newUsername))
        {
            newUsername = newUsername.Trim();
            bool taken = await _ctx.Users.AnyAsync(u => u.Username == newUsername && u.UserId != userId);
            if (taken) throw new InvalidOperationException($"Benutzername '{newUsername}' ist bereits vergeben.");
            user.Username = newUsername;
        }

        if (!string.IsNullOrWhiteSpace(newPassword))
        {
            if (newPassword.Length < 6)
                throw new ArgumentException("Passwort muss mindestens 6 Zeichen lang sein.");
            user.PasswordHash = PasswordHasher.Hash(newPassword);
        }

        if (isActive.HasValue)
            user.IsActive = isActive.Value;

        await _ctx.SaveChangesAsync();
        _logger.LogInformation("User {UserId} updated by {UpdatedBy}", userId, updatedBy);
    }

    public async Task<List<User>> GetAllUsersAsync() =>
        await _ctx.Users.AsNoTracking().OrderBy(u => u.Username).ToListAsync();

    public async Task<bool> AnyUserExistsAsync() =>
        await _ctx.Users.AnyAsync();
}
