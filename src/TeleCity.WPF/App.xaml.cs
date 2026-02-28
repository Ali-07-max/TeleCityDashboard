using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using TeleCity.Application.Interfaces;
using TeleCity.Infrastructure.Backup;
using TeleCity.Infrastructure.Data;
using TeleCity.Infrastructure.Export;
using TeleCity.Infrastructure.Locking;
using TeleCity.Infrastructure.Services;
using TeleCity.WPF.Services;
using TeleCity.WPF.ViewModels;
using TeleCity.WPF.Views;

namespace TeleCity.WPF;

public partial class App : System.Windows.Application
{
    private IHost _host = null!;
    public static IServiceProvider Services { get; private set; } = null!;
    public static SessionContext Session { get; } = new();
    public static MainWindow? MainWindowInstance { get; set; }

    protected override async void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);

        // ── 1. Load configuration ──────────────────────────────────────────
        // First, try to load from user-writable APPDATA folder
        var appDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TeleCityDashboard");
        var appDataSettingsFile = Path.Combine(appDataFolder, "settings.json");
        
        // Build config: load both APPDATA (user settings) and Program Files (default/fallback)
        // IMPORTANT: APPDATA must be added LAST so its values take precedence!
        var configBuilder = new ConfigurationBuilder()
            .SetBasePath(AppDomain.CurrentDomain.BaseDirectory);
        
        // Load installed appsettings.json first (default values)
        configBuilder.AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);
        
        // If user settings exist in APPDATA, load them AFTER to override defaults
        if (File.Exists(appDataSettingsFile))
        {
            configBuilder.AddJsonFile(appDataSettingsFile, optional: true, reloadOnChange: false);
        }
        
        var config = configBuilder.Build();

        // ── 2. Configure Serilog ───────────────────────────────────────────
        var logDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TeleCityDashboard", "logs");
        Directory.CreateDirectory(logDir);

        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(config)
            .WriteTo.File(
                Path.Combine(logDir, "telecity-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        Log.Information("TeleCity Dashboard starting. Version 1.0.0");

        // ── 2b. Load language preference ─────────────────────────────────
        var language = config["TeleCity:Language"] ?? "de";
        LocalizationService.Instance.SetLanguage(language);
        Log.Information("Language set to: {Language}", language);

        // ── 3. First-run gate: OneDrive folder must be configured ──────────
        var oneDrivePath = config["TeleCity:OneDriveFolderPath"] ?? string.Empty;

        string? wizardUsername = null;
        string? wizardPassword = null;

        if (string.IsNullOrWhiteSpace(oneDrivePath) || !Directory.Exists(oneDrivePath))
        {
            // Show wizard using a temporary lightweight host (no DbContext needed).
            // The wizard ONLY saves the chosen path to appsettings.json and
            // captures the owner credentials in memory — no DB work happens here.
            var wizardHost = Host.CreateDefaultBuilder()
                .UseSerilog()
                .ConfigureAppConfiguration(cfg => cfg.AddConfiguration(config))
                .ConfigureServices((_, services) =>
                {
                    services.AddTransient<FirstRunViewModel>();
                    services.AddTransient<FirstRunWindow>();
                })
                .Build();

            await wizardHost.StartAsync();

            var wizard = wizardHost.Services.GetRequiredService<FirstRunWindow>();
            var result = wizard.ShowDialog();

            // Capture credentials before disposing the host
            if (result == true)
            {
                wizardUsername = wizard.CapturedUsername;
                wizardPassword = wizard.CapturedPassword;
            }

            await wizardHost.StopAsync();
            wizardHost.Dispose();

            if (result != true)
            {
                Log.Information("First-run wizard cancelled. Exiting.");
                Shutdown();
                return;
            }

            // Reload config — wizard wrote the new path to appsettings.json
            config = new ConfigurationBuilder()
                .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
                .Build();

            oneDrivePath = config["TeleCity:OneDriveFolderPath"] ?? string.Empty;
        }

        // ── 4. Build production DI host ────────────────────────────────────
        _host = BuildHost(config);
        Services = _host.Services;
        await _host.StartAsync();

        // Store paths in session
        Session.DbPath       = Path.Combine(oneDrivePath, "telecity.db");
        Session.BackupFolder = oneDrivePath;

        // ── 5. Initialize database (runs EF migrations → creates all tables) ──
        try
        {
            var initializer = Services.GetRequiredService<DatabaseInitializer>();
            await initializer.InitializeAsync();

            // If this was a fresh first-run, create the owner account now.
            // We use the production host's scoped UserService so the account
            // lands in the real OneDrive telecity.db — not a temp file.
            if (wizardUsername != null && wizardPassword != null)
            {
                using var scope = Services.CreateScope();
                var userService = scope.ServiceProvider.GetRequiredService<IUserService>();
                var anyUser = await userService.AnyUserExistsAsync();
                if (!anyUser)
                {
                    await userService.CreateUserAsync(
                        wizardUsername, wizardPassword, TeleCity.Domain.Enums.UserRole.Owner, 0);
                    Log.Information("Owner account '{Username}' created in production database.", wizardUsername);
                }
            }

            var (ok, msg) = await initializer.CheckIntegrityAsync();
            if (!ok)
            {
                Session.DatabaseCorrupted = true;
                System.Windows.MessageBox.Show(
                    $"WARNUNG: Datenbankintegritätsprüfung fehlgeschlagen:\n\n{msg}\n\n" +
                    "Schreibzugriff ist gesperrt. Bitte verwenden Sie 'Sicherung → Wiederherstellen' " +
                    "um die letzte gute Sicherung zu laden.",
                    "Datenbankfehler", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Database initialization failed.");
            System.Windows.MessageBox.Show(
                $"Datenbankfehler beim Start:\n\n{ex.Message}",
                "Kritischer Fehler", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            Shutdown();
            return;
        }

        // ── 6. Periodic backup cleanup ─────────────────────────────────────
        _ = CleanupBackupsInBackground(config);

        // ── 7. Show Login ──────────────────────────────────────────────────
        var login = Services.GetRequiredService<LoginWindow>();
        login.Show();
    }

    private static IHost BuildHost(IConfiguration config)
    {
        return Host.CreateDefaultBuilder()
            .UseSerilog()
            .ConfigureAppConfiguration(cfg => cfg.AddConfiguration(config))
            .ConfigureServices((ctx, services) => ConfigureServices(ctx.Configuration, services))
            .Build();
    }

    private static void ConfigureServices(IConfiguration config, IServiceCollection services)
    {
        var tc           = config.GetSection("TeleCity");
        var oneDrivePath = tc["OneDriveFolderPath"] ?? string.Empty;

        // By the time this runs, the OneDrive path is already set in config
        // (either it was there before, or the wizard just wrote it).
        var dbPath       = Path.Combine(oneDrivePath, "telecity.db");
        var backupFolder = oneDrivePath;

        Directory.CreateDirectory(oneDrivePath);

        int lockTimeout  = int.TryParse(tc["LockTimeoutSeconds"],     out var lt) ? lt : 15;
        int staleTimeout = int.TryParse(tc["StaleLockTimeoutSeconds"], out var st) ? st : 30;

        // DbContext — always points to the real OneDrive path
        services.AddDbContext<TeleCityDbContext>(opt =>
            opt.UseSqlite($"Data Source={dbPath};Foreign Keys=True;"),
            ServiceLifetime.Scoped);

        // Infrastructure
        services.AddSingleton<DatabaseInitializer>(sp => new DatabaseInitializer(
            sp.GetRequiredService<IServiceScopeFactory>(),
            sp.GetRequiredService<ILogger<DatabaseInitializer>>(),
            dbPath));
        services.AddSingleton<IBackupService, BackupService>();
        services.AddSingleton<ILockService>(sp => new OneDriveLockService(
            oneDrivePath,
            sp.GetRequiredService<ILogger<OneDriveLockService>>(),
            lockTimeout, staleTimeout));

        // Scoped services
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IUserService,  UserService>();
        services.AddScoped<IDailyRecordService>(sp => new DailyRecordService(
            sp.GetRequiredService<TeleCityDbContext>(),
            sp.GetRequiredService<ILockService>(),
            sp.GetRequiredService<IBackupService>(),
            sp.GetRequiredService<IAuditService>(),
            sp.GetRequiredService<ILogger<DailyRecordService>>(),
            dbPath, backupFolder));
        services.AddScoped<IDebtService>(sp => new DebtService(
            sp.GetRequiredService<TeleCityDbContext>(),
            sp.GetRequiredService<ILockService>(),
            sp.GetRequiredService<IBackupService>(),
            sp.GetRequiredService<IAuditService>(),
            sp.GetRequiredService<ILogger<DebtService>>(),
            dbPath, backupFolder));
        services.AddScoped<IFundService>(sp => new FundService(
            sp.GetRequiredService<TeleCityDbContext>(),
            sp.GetRequiredService<ILockService>(),
            sp.GetRequiredService<IBackupService>(),
            sp.GetRequiredService<IAuditService>(),
            sp.GetRequiredService<ILogger<FundService>>(),
            dbPath, backupFolder));
        services.AddScoped<IExcelExportService>(sp => new ExcelExportService(
            sp.GetRequiredService<IDailyRecordService>(),
            sp.GetRequiredService<ICompanyService>(),
            sp.GetRequiredService<ILogger<ExcelExportService>>()));
        services.AddScoped<IPdfExportService,   PdfExportService>();
        services.AddScoped<ICompanyService,    CompanyService>();

        // Session
        services.AddSingleton(App.Session);

        // Database watcher for multi-PC synchronization
        services.AddSingleton<DatabaseWatcherService>();

        // ViewModels (transient — new instance per navigation)
        services.AddTransient<LoginViewModel>();
        services.AddTransient<DashboardViewModel>(sp => new DashboardViewModel(
            sp.GetRequiredService<IDailyRecordService>(),
            sp.GetRequiredService<IDebtService>(),
            sp.GetRequiredService<IExcelExportService>(),
            sp.GetRequiredService<IPdfExportService>(),
            sp.GetRequiredService<SessionContext>()));
        services.AddTransient<QuickEntryViewModel>(sp => new QuickEntryViewModel(
            sp.GetRequiredService<IDailyRecordService>(),
            sp.GetRequiredService<IDebtService>(),
            sp.GetRequiredService<ICompanyService>(),
            sp.GetRequiredService<SessionContext>()));
        services.AddTransient<DailyRecordsViewModel>(sp => new DailyRecordsViewModel(
            sp.GetRequiredService<IDailyRecordService>(),
            sp.GetRequiredService<IExcelExportService>(),
            sp.GetRequiredService<IPdfExportService>(),
            sp.GetRequiredService<ICompanyService>(),
            sp.GetRequiredService<SessionContext>()));
        services.AddTransient<DebtsViewModel>();
        services.AddTransient<FundsViewModel>();
        services.AddTransient<UsersViewModel>();
        services.AddTransient<AuditViewModel>();
        services.AddTransient<BackupViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<ImportViewModel>();

        // Windows
        services.AddTransient<LoginWindow>();
        // MainWindow must be transient, not singleton, because it can be closed and recreated
        // This fixes the "Cannot set Visibility or call Show after Window has closed" error after logout
        services.AddTransient<MainWindow>();
    }

    private static async Task CleanupBackupsInBackground(IConfiguration config)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(30)); // wait until app is settled
            var tc           = config.GetSection("TeleCity");
            var oneDrivePath = tc["OneDriveFolderPath"] ?? string.Empty;
            if (string.IsNullOrWhiteSpace(oneDrivePath)) return;

            int retention = int.TryParse(tc["BackupRetentionDays"], out var r) ? r : 30;
            var backup    = Services.GetRequiredService<IBackupService>();
            await backup.CleanOldBackupsAsync(oneDrivePath, retention);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Background backup cleanup failed (non-fatal).");
        }
    }

    protected override async void OnExit(System.Windows.ExitEventArgs e)
    {
        if (Session.CurrentUser != null)
        {
            try
            {
                var audit = Services.GetRequiredService<IAuditService>();
                await audit.LogAsync(Session.CurrentUserId, Session.CurrentRole,
                    TeleCity.Domain.Enums.AuditActionType.Logout, "Session");
            }
            catch { }
        }

        Log.Information("Application exiting.");
        Log.CloseAndFlush();

        if (_host != null)
        {
            await _host.StopAsync(TimeSpan.FromSeconds(3));
            _host.Dispose();
        }

        base.OnExit(e);
    }
}
