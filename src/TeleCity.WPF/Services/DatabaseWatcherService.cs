using System.IO;

namespace TeleCity.WPF.Services;

/// <summary>
/// Service that watches the database file for changes and notifies listeners.
/// This enables auto-refresh when data is saved from another PC via OneDrive.
/// </summary>
public class DatabaseWatcherService : IDisposable
{
    private FileSystemWatcher? _watcher;
    private readonly object _lock = new();
    private DateTime _lastNotification = DateTime.MinValue;
    
    /// <summary>
    /// Minimum interval between notifications to avoid spam (in milliseconds).
    /// </summary>
    private const int MinNotificationIntervalMs = 2000;

    /// <summary>
    /// Event raised when the database file changes.
    /// </summary>
    public event EventHandler? DatabaseChanged;

    /// <summary>
    /// Start watching the database file for changes.
    /// </summary>
    /// <param name="dbPath">Full path to the database file (e.g., "C:\Users\...\OneDrive\telecity.db")</param>
    public void StartWatching(string dbPath)
    {
        StopWatching();

        if (string.IsNullOrEmpty(dbPath) || !File.Exists(dbPath))
        {
            Serilog.Log.Warning("DatabaseWatcherService: Invalid database path {DbPath}", dbPath);
            return;
        }

        var folder = Path.GetDirectoryName(dbPath);
        var fileName = Path.GetFileName(dbPath);

        if (string.IsNullOrEmpty(folder) || string.IsNullOrEmpty(fileName))
        {
            Serilog.Log.Warning("DatabaseWatcherService: Could not extract folder or filename from {DbPath}", dbPath);
            return;
        }

        _watcher = new FileSystemWatcher
        {
            Path = folder,
            Filter = fileName,
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
            EnableRaisingEvents = true
        };

        _watcher.Changed += OnDatabaseChanged;

        Serilog.Log.Information("DatabaseWatcherService: Started watching {FileName} in {Folder}", fileName, folder);
    }

    /// <summary>
    /// Stop watching for database changes.
    /// </summary>
    public void StopWatching()
    {
        lock (_lock)
        {
            if (_watcher != null)
            {
                _watcher.EnableRaisingEvents = false;
                _watcher.Changed -= OnDatabaseChanged;
                _watcher.Dispose();
                _watcher = null;
                Serilog.Log.Information("DatabaseWatcherService: Stopped watching");
            }
        }
    }

    private void OnDatabaseChanged(object sender, FileSystemEventArgs e)
    {
        lock (_lock)
        {
            // Debounce: ignore if we just notified (to avoid spam from own writes)
            var now = DateTime.Now;
            if ((now - _lastNotification).TotalMilliseconds < MinNotificationIntervalMs)
            {
                return;
            }
            _lastNotification = now;
        }

        Serilog.Log.Debug("DatabaseWatcherService: Database changed detected: {FullPath}", e.FullPath);

        // Raise event on UI thread
        System.Windows.Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            DatabaseChanged?.Invoke(this, EventArgs.Empty);
        });
    }

    /// <summary>
    /// Call this after saving data to skip the next change notification (to avoid self-refresh).
    /// </summary>
    public void SkipNextChange()
    {
        lock (_lock)
        {
            _lastNotification = DateTime.Now;
        }
    }

    /// <summary>
    /// Record that data was saved locally (to prevent self-triggered refresh).
    /// Alias for SkipNextChange() for compatibility.
    /// </summary>
    public void RecordLocalChange()
    {
        SkipNextChange();
    }

    public void Dispose()
    {
        StopWatching();
    }
}
