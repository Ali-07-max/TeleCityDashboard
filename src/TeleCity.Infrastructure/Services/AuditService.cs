using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;
using TeleCity.Infrastructure.Data;

namespace TeleCity.Infrastructure.Services;

public class AuditService : IAuditService
{
    private readonly TeleCityDbContext _ctx;
    private readonly ILogger<AuditService> _logger;

    private static readonly JsonSerializerOptions _jsonOpts = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public AuditService(TeleCityDbContext ctx, ILogger<AuditService> logger)
    {
        _ctx = ctx;
        _logger = logger;
    }

    public async Task LogAsync(
        int userId,
        string role,
        AuditActionType actionType,
        string entityType,
        string? entityId    = null,
        long? amountCents   = null,
        object? before      = null,
        object? after       = null)
    {
        try
        {
            var log = new AuditLog
            {
                UserId         = userId,
                Role           = role,
                DeviceName     = Environment.MachineName,
                ActionType     = actionType,
                EntityType     = entityType,
                EntityId       = entityId,
                AmountCents    = amountCents,
                BeforeJson     = before != null ? JsonSerializer.Serialize(before, _jsonOpts) : null,
                AfterJson      = after  != null ? JsonSerializer.Serialize(after,  _jsonOpts) : null,
                CreatedAtUtc   = DateTime.UtcNow,
                CreatedAtLocal = DateTime.Now
            };

            _ctx.AuditLogs.Add(log);
            await _ctx.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Audit failure must never crash the main operation
            _logger.LogError(ex, "Failed to write audit log for action {ActionType} by user {UserId}", actionType, userId);
        }
    }

    public async Task<List<AuditLog>> GetLogsAsync(
        DateTime? from,
        DateTime? to,
        string? username,
        AuditActionType? actionType,
        int maxRows = 500)
    {
        var query = _ctx.AuditLogs
            .AsNoTracking()
            .Include(l => l.User)
            .AsQueryable();

        if (from.HasValue)
            query = query.Where(l => l.CreatedAtUtc >= from.Value);
        if (to.HasValue)
            query = query.Where(l => l.CreatedAtUtc <= to.Value);
        if (!string.IsNullOrWhiteSpace(username))
        {
            var lower = username.Trim().ToLower();
            query = query.Where(l => l.User.Username.ToLower().Contains(lower));
        }
        if (actionType.HasValue)
            query = query.Where(l => l.ActionType == actionType.Value);

        return await query
            .OrderByDescending(l => l.CreatedAtUtc)
            .Take(maxRows)
            .ToListAsync();
    }
}
