using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.IO;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;

namespace TeleCity.Infrastructure.Data;

/// <summary>
/// Singleton that applies EF Core migrations and configures SQLite pragmas at startup.
/// Uses IServiceScopeFactory to resolve a scoped DbContext safely.
/// </summary>
public class DatabaseInitializer
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DatabaseInitializer> _logger;
    private readonly string _dbPath;

    public DatabaseInitializer(IServiceScopeFactory scopeFactory, ILogger<DatabaseInitializer> logger, string dbPath)
    {
        _scopeFactory = scopeFactory;
        _logger       = logger;
        _dbPath       = dbPath;
    }

    /// <summary>Applies pending migrations and sets SQLite PRAGMA settings.</summary>
    public async Task InitializeAsync()
    {
        // CRITICAL: Check if the database file exists BEFORE attempting to create/connect
        // This prevents the system from automatically creating a new database file
        // which would cause synchronization issues in multi-PC setups (OneDrive)
        if (!File.Exists(_dbPath))
        {
            var errorMessage = $"Datenbankdatei nicht gefunden: {_dbPath}\n\n" +
                "Die Datenbankdatei 'telecity.db' muss im OneDrive-Ordner vorhanden sein.\n" +
                "Bitte stellen Sie sicher, dass die Datei existiert und mit anderen PCs synchronisiert wird.\n\n" +
                "Ein neues Datenbank wird NICHT automatisch erstellt.";
            
            _logger.LogError("Database file not found: {DbPath}. Refusing to create a new database.", _dbPath);
            throw new FileNotFoundException(errorMessage, _dbPath);
        }

        _logger.LogInformation("Database file found at: {DbPath}", _dbPath);

        using var scope = _scopeFactory.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<TeleCityDbContext>();

        _logger.LogInformation("Applying EF Core migrations…");
        await ctx.Database.MigrateAsync();

        // Ensure DifferenceCents column exists (for databases created before this field was added)
        try
        {
            // First check if column exists
            var conn = ctx.Database.GetDbConnection();
            var wasOpen = conn.State == System.Data.ConnectionState.Open;
            if (!wasOpen) await conn.OpenAsync();
            
            bool columnExists = false;
            await using (var checkCmd = conn.CreateCommand())
            {
                checkCmd.CommandText = "PRAGMA table_info(DailyRecords)";
                await using var reader = await checkCmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var colName = reader.GetString(1);
                    if (colName == "DifferenceCents")
                    {
                        columnExists = true;
                        break;
                    }
                }
            }
            if (!wasOpen) await conn.CloseAsync();

            if (!columnExists)
            {
                await ctx.Database.ExecuteSqlRawAsync(@"
                    ALTER TABLE DailyRecords ADD COLUMN DifferenceCents INTEGER NOT NULL DEFAULT 0;
                ");
                _logger.LogInformation("Added DifferenceCents column to DailyRecords table.");
            }
            else
            {
                _logger.LogInformation("DifferenceCents column already exists.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error checking/adding DifferenceCents column: {Message}", ex.Message);
        }

        // SQLite safety + performance pragmas
        await ctx.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
        await ctx.Database.ExecuteSqlRawAsync("PRAGMA busy_timeout=5000;");
        await ctx.Database.ExecuteSqlRawAsync("PRAGMA synchronous=NORMAL;");
        await ctx.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys=ON;");
        await ctx.Database.ExecuteSqlRawAsync("PRAGMA wal_autocheckpoint=1000;");
        await ctx.Database.ExecuteSqlRawAsync("PRAGMA cache_size=-8000;");  // 8MB cache

        _logger.LogInformation("Database initialised — WAL mode active.");

        // Seed default companies if none exist
        await SeedDefaultCompaniesAsync(scope.ServiceProvider);
    }

    private async Task SeedDefaultCompaniesAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<TeleCityDbContext>();

        // Check if companies already exist
        if (await ctx.Companies.AnyAsync())
        {
            _logger.LogInformation("Companies already seeded, skipping.");
            return;
        }

        _logger.LogInformation("Seeding default companies…");

        var defaultCompanies = new List<Company>
        {
            new() { Name = "Demcom", DisplayName = "Demcom +", Type = CompanyType.IncomeOnly, DisplayOrder = 1, IsActive = true },
            new() { Name = "Demcom", DisplayName = "Demcom -", Type = CompanyType.ExpenseOnly, DisplayOrder = 2, IsActive = true },
            new() { Name = "ATG", DisplayName = "ATG +", Type = CompanyType.IncomeOnly, DisplayOrder = 3, IsActive = true },
            new() { Name = "ATG", DisplayName = "ATG -", Type = CompanyType.ExpenseOnly, DisplayOrder = 4, IsActive = true },
            new() { Name = "WesternUnion", DisplayName = "Western Union", Type = CompanyType.Both, DisplayOrder = 5, IsActive = true },
            new() { Name = "MoneyGram", DisplayName = "MoneyGram", Type = CompanyType.Both, DisplayOrder = 6, IsActive = true },
            new() { Name = "RIA", DisplayName = "RIA", Type = CompanyType.Both, DisplayOrder = 7, IsActive = true },
            new() { Name = "Sonstige", DisplayName = "Sonstige", Type = CompanyType.Other, DisplayOrder = 8, IsActive = true },
            new() { Name = "Telfaz", DisplayName = "Telfaz / TV", Type = CompanyType.Other, DisplayOrder = 9, IsActive = true },
        };

        ctx.Companies.AddRange(defaultCompanies);
        await ctx.SaveChangesAsync();

        _logger.LogInformation("Seeded {Count} default companies.", defaultCompanies.Count);
    }

    /// <summary>Runs PRAGMA integrity_check. Returns (true, "ok") if database is healthy.</summary>
    public async Task<(bool Ok, string Message)> CheckIntegrityAsync()
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var ctx  = scope.ServiceProvider.GetRequiredService<TeleCityDbContext>();
            var conn = ctx.Database.GetDbConnection();

            var wasOpen = conn.State == System.Data.ConnectionState.Open;
            if (!wasOpen) await conn.OpenAsync();

            var results = new List<string>();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA integrity_check;";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                results.Add(reader.GetString(0));

            if (!wasOpen) await conn.CloseAsync();

            if (results.Count == 1 && results[0] == "ok")
            {
                _logger.LogInformation("Database integrity check: OK");
                return (true, "ok");
            }

            var detail = string.Join(Environment.NewLine, results);
            _logger.LogError("Database integrity check FAILED:\n{Detail}", detail);
            return (false, detail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception during integrity check");
            return (false, ex.Message);
        }
    }
}
