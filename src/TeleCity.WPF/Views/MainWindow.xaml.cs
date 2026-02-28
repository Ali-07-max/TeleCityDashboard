using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Controls;
using TeleCity.Domain.Enums;
using TeleCity.WPF.Services;
using TeleCity.WPF.ViewModels;

namespace TeleCity.WPF.Views;

public partial class MainWindow : Window
{
    private DatabaseWatcherService? _dbWatcher;

    public MainWindow()
    {
        InitializeComponent();
        App.MainWindowInstance = this; // Store reference for quick navigation
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var user = App.Session.CurrentUser;
        var role = user?.Role == UserRole.Owner ? "Inhaber" : "Mitarbeiter";
        UserLabel.Text = $"{user?.Username}\n({role})";

        // Show/hide owner-only nav
        bool isOwner = App.Session.IsOwner;
        UsersNavBtn.Visibility    = isOwner ? Visibility.Visible : Visibility.Collapsed;
        AuditNavBtn.Visibility    = isOwner ? Visibility.Visible : Visibility.Collapsed;
        BackupNavBtn.Visibility   = isOwner ? Visibility.Visible : Visibility.Collapsed;
        ImportNavBtn.Visibility   = isOwner ? Visibility.Visible : Visibility.Collapsed;
        SettingsNavBtn.Visibility = isOwner ? Visibility.Visible : Visibility.Collapsed;

        // Show corruption banner if needed
        if (App.Session.DatabaseCorrupted)
            CorruptionBanner.Visibility = Visibility.Visible;

        // Initialize database watcher for multi-PC synchronization
        InitializeDatabaseWatcher();

        NavigateToPage("Dashboard");
    }

    /// <summary>
    /// Initialize the FileSystemWatcher to monitor database changes from other PCs.
    /// </summary>
    private void InitializeDatabaseWatcher()
    {
        try
        {
            var dbPath = App.Session.DbPath;
            if (string.IsNullOrEmpty(dbPath))
            {
                System.Diagnostics.Debug.WriteLine("[MainWindow] No database path configured");
                return;
            }

            _dbWatcher = App.Services.GetRequiredService<DatabaseWatcherService>();
            _dbWatcher.DatabaseChanged += OnDatabaseChanged;
            _dbWatcher.StartWatching(dbPath);

            System.Diagnostics.Debug.WriteLine($"[MainWindow] Database watcher started for: {dbPath}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MainWindow] Failed to initialize database watcher: {ex.Message}");
        }
    }

    /// <summary>
    /// Called when database changes are detected (from another PC).
    /// </summary>
    private void OnDatabaseChanged(object? sender, EventArgs e)
    {
        // Show the data changed notification banner
        Dispatcher.InvokeAsync(() =>
        {
            DataChangedBanner.Visibility = Visibility.Visible;
            
            // Auto-hide after 10 seconds
            _ = Task.Delay(10000).ContinueWith(_ =>
            {
                Dispatcher.InvokeAsync(() => DataChangedBanner.Visibility = Visibility.Collapsed);
            });
        });
    }

    /// <summary>
    /// Handle click on the data changed notification banner - refresh the current view.
    /// </summary>
    private void OnDataChangedBannerClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        // Hide banner
        DataChangedBanner.Visibility = Visibility.Collapsed;

        // Refresh current page
        NavigateToPage(_lastPage);
    }

    /// <summary>
    /// Record that data was saved locally (to prevent self-triggered refresh).
    /// </summary>
    public void RecordLocalChange()
    {
        _dbWatcher?.RecordLocalChange();
    }

    private void OnNavClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tag)
            NavigateToPage(tag);
    }

    // Track last page to detect when returning to Dashboard
    private string _lastPage = string.Empty;

    /// <summary>Public so DashboardView can call it for quick-navigation buttons.</summary>
    public void NavigateToPage(string page)
    {
        object? view = page switch
        {
            "Dashboard"    => ResolveDashboard(),
            "QuickEntry"   => Resolve<QuickEntryView,   QuickEntryViewModel>(),
            "DailyRecords" => Resolve<DailyRecordsView, DailyRecordsViewModel>(),
            "Debts"        => Resolve<DebtsView,        DebtsViewModel>(),
            "Funds"        => Resolve<FundsView,        FundsViewModel>(),
            "Users"    when App.Session.IsOwner => Resolve<UsersView,    UsersViewModel>(),
            "Audit"    when App.Session.IsOwner => Resolve<AuditView,    AuditViewModel>(),
            "Backup"   when App.Session.IsOwner => Resolve<BackupView,   BackupViewModel>(),
            "Import"   when App.Session.IsOwner => Resolve<ImportView,   ImportViewModel>(),
            "Settings" when App.Session.IsOwner => Resolve<SettingsView, SettingsViewModel>(),
            _ => null
        };

        if (view != null)
        {
            _lastPage = page;
            MainContent.Content = view;
        }
    }

    /// <summary>Special handling for Dashboard to refresh data when returning from other pages</summary>
    private DashboardView ResolveDashboard()
    {
        var vm = App.Services.GetRequiredService<DashboardViewModel>();
        var view = new DashboardView { DataContext = vm };

        // Always refresh when returning to Dashboard (e.g., from Debts after adding transaction)
        _ = vm.RefreshAllAsync();

        return view;
    }

    private static TView Resolve<TView, TViewModel>()
        where TView    : FrameworkElement, new()
        where TViewModel : class
    {
        var vm   = App.Services.GetRequiredService<TViewModel>();
        var view = new TView { DataContext = vm };

        if (vm is IAsyncLoadable loadable)
            _ = loadable.LoadAsync();

        // Wire up navigation actions for specific view models
        if (vm is QuickEntryViewModel quickVm)
        {
            quickVm.NavigateToDebts = () =>
            {
                // Use the existing MainWindow instance, not a new one
                if (App.MainWindowInstance != null)
                {
                    App.MainWindowInstance.NavigateToPage("Debts");
                }
            };
        }

        return view;
    }

    private void OnLogout(object sender, RoutedEventArgs e)
    {
        // Hide this window instead of closing - allows for re-login flow
        Hide();
        // The LoginWindow's Closed event handler will show a new login window
    }
}
