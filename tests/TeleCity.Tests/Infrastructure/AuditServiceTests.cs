using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TeleCity.Domain.Enums;
using TeleCity.Infrastructure.Data;
using TeleCity.Infrastructure.Services;
using Xunit;

namespace TeleCity.Tests.Infrastructure;

public class AuditServiceTests : IDisposable
{
    private readonly TeleCityDbContext   _ctx;
    private readonly AuditService        _audit;
    private bool                          _disposed;

    public AuditServiceTests()
    {
        var opts = new DbContextOptionsBuilder<TeleCityDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        _ctx = new TeleCityDbContext(opts);
        _ctx.Database.OpenConnection();
        _ctx.Database.EnsureCreated();

        // Seed a test user so AuditLog FK is satisfied
        var user = new TeleCity.Domain.Entities.User
        {
            Username     = "testuser",
            PasswordHash = "placeholder",
            Role         = UserRole.Owner,
            IsActive     = true
        };
        _ctx.Users.Add(user);
        _ctx.SaveChanges();

        _audit = new AuditService(_ctx, NullLogger<AuditService>.Instance);
    }

    public void Dispose()
    {
        if (!_disposed && _ctx != null)
        {
            try
            {
                _ctx.Database.CloseConnection();
            }
            catch (ObjectDisposedException)
            {
                // Context already disposed, ignore
            }
            
            try
            {
                _ctx.Dispose();
            }
            catch (ObjectDisposedException)
            {
                // Context already disposed, ignore
            }
            
            _disposed = true;
        }
    }

    [Fact]
    public async Task LogAsync_CreatesEntry()
    {
        await _audit.LogAsync(1, "Owner", AuditActionType.Login, "Session");

        var logs = await _ctx.AuditLogs.ToListAsync();
        logs.Should().HaveCount(1);
    }

    [Fact]
    public async Task LogAsync_StoresDeviceName()
    {
        await _audit.LogAsync(1, "Owner", AuditActionType.Login, "Session");

        var log = await _ctx.AuditLogs.FirstAsync();
        log.DeviceName.Should().Be(Environment.MachineName);
    }

    [Fact]
    public async Task LogAsync_WithBeforeAfter_SerializesJson()
    {
        var before = new { Amount = 100 };
        var after  = new { Amount = 200 };

        await _audit.LogAsync(1, "Owner", AuditActionType.UpdateRecord, "DailyRecord",
            "42", 200, before, after);

        var log = await _ctx.AuditLogs.FirstAsync();
        log.BeforeJson.Should().Contain("100");
        log.AfterJson.Should().Contain("200");
    }

    [Fact]
    public async Task GetLogsAsync_DateFilter_ReturnsOnlyMatchingLogs()
    {
        await _audit.LogAsync(1, "Owner", AuditActionType.Login, "Session");

        var from    = DateTime.UtcNow.AddMinutes(-1);
        var to      = DateTime.UtcNow.AddMinutes(1);
        var results = await _audit.GetLogsAsync(from, to, null, null);

        results.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetLogsAsync_ActionTypeFilter_ReturnsOnlyMatchingActions()
    {
        await _audit.LogAsync(1, "Owner", AuditActionType.Login,        "Session");
        await _audit.LogAsync(1, "Owner", AuditActionType.CreateRecord, "DailyRecord");

        var results = await _audit.GetLogsAsync(null, null, null, AuditActionType.Login);
        results.Should().HaveCount(1);
        results[0].ActionType.Should().Be(AuditActionType.Login);
    }

    [Fact]
    public async Task LogAsync_ShouldNotThrow_WhenExceptionOccurs()
    {
        // Dispose context to simulate DB failure — service should swallow exception
        _ctx.Dispose();

        Func<Task> act = () => _audit.LogAsync(1, "Owner", AuditActionType.Login, "Session");
        await act.Should().NotThrowAsync("audit failures must never crash the main operation");
    }
}
