using Microsoft.Extensions.Logging;
using TeleCity.Application.Interfaces;

namespace TeleCity.Infrastructure.Locking;

/// <summary>
/// Application-level single-writer lock using a shared file in the OneDrive folder.
/// Prevents simultaneous writes from multiple PCs.
///
/// Protocol:
///   - Lock file: [folder]/telecity_write.lock
///   - Content:   ISO8601-timestamp | MachineName | ProcessId
///   - Heartbeat: updated every 5 s while lock is held
///   - Stale:     lock older than 30 s with no heartbeat → safe to take over
///   - Acquire timeout: 15 s (configurable)
/// </summary>
public sealed class OneDriveLockService : ILockService
{
    private readonly string _lockFilePath;
    private readonly ILogger<OneDriveLockService> _logger;
    private readonly TimeSpan _staleLockTimeout;
    private readonly TimeSpan _acquireTimeout;

    // In-process mutual exclusion so only one Task at a time tries the file lock
    private readonly SemaphoreSlim _localGate = new(1, 1);

    private bool _isLocked;
    public bool IsLocked => _isLocked;

    public OneDriveLockService(
        string oneDriveFolder,
        ILogger<OneDriveLockService> logger,
        int acquireTimeoutSeconds = 15,
        int staleLockTimeoutSeconds = 30)
    {
        _lockFilePath    = Path.Combine(oneDriveFolder, "telecity_write.lock");
        _logger          = logger;
        _acquireTimeout  = TimeSpan.FromSeconds(acquireTimeoutSeconds);
        _staleLockTimeout= TimeSpan.FromSeconds(staleLockTimeoutSeconds);
    }

    public async Task<IDisposable> AcquireWriteLockAsync(CancellationToken ct = default)
    {
        // 1) Local gate — only one in-process thread attempts the file at a time
        if (!await _localGate.WaitAsync(_acquireTimeout, ct))
            throw new TimeoutException(
                "Lokale Schreibsperre konnte nicht erworben werden. Ein anderer Vorgang läuft bereits.");

        try
        {
            var deadline = DateTime.UtcNow + _acquireTimeout;

            while (DateTime.UtcNow < deadline)
            {
                ct.ThrowIfCancellationRequested();

                if (await TryAcquireFileLockAsync())
                {
                    _isLocked = true;
                    _logger.LogDebug("Write lock acquired on {Machine}", Environment.MachineName);

                    // Start heartbeat
                    var heartbeatCts = new CancellationTokenSource();
                    _ = RunHeartbeatAsync(heartbeatCts.Token);

                    return new WriteLockHandle(() =>
                    {
                        heartbeatCts.Cancel();
                        TryDeleteLockFile();
                        _isLocked = false;
                        _localGate.Release();
                        _logger.LogDebug("Write lock released.");
                    });
                }

                await Task.Delay(500, ct);
            }

            _localGate.Release();
            throw new TimeoutException(
                "Datenbanksperre konnte nicht erworben werden. Möglicherweise schreibt gerade ein anderer PC. " +
                "Bitte warten Sie einen Moment und versuchen Sie es erneut.");
        }
        catch
        {
            // Release local gate on any exception EXCEPT when WriteLockHandle was returned
            // (the handle's Dispose will release it in the normal path)
            // We reach here only for the timeout path above, which already released, or for ct cancellation
            try { _localGate.Release(); } catch { /* already released */ }
            throw;
        }
    }

    // ── Private helpers ──────────────────────────────────────────────────────

    private async Task<bool> TryAcquireFileLockAsync()
    {
        try
        {
            // Check if an existing lock is stale
            if (File.Exists(_lockFilePath))
            {
                string content;
                try { content = await File.ReadAllTextAsync(_lockFilePath); }
                catch { return false; } // Can't read → assume held

                var parts = content.Split('|');
                if (parts.Length >= 1 &&
                    DateTime.TryParse(parts[0], null,
                        System.Globalization.DateTimeStyles.RoundtripKind, out var heartbeat))
                {
                    if (DateTime.UtcNow - heartbeat < _staleLockTimeout)
                    {
                        var holder = parts.Length >= 2 ? parts[1] : "unknown";
                        _logger.LogDebug("Lock held by {Holder}, waiting…", holder);
                        return false;
                    }

                    _logger.LogWarning("Stale lock detected (last heartbeat {HB}), recovering.", heartbeat);
                    TryDeleteLockFile();
                }
            }

            // Atomic create (FileMode.CreateNew fails if file already exists)
            await using var fs = new FileStream(
                _lockFilePath, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 4096, FileOptions.WriteThrough);

            var info = BuildLockContent();
            var bytes = System.Text.Encoding.UTF8.GetBytes(info);
            await fs.WriteAsync(bytes);
            await fs.FlushAsync();

            return true;
        }
        catch (IOException)
        {
            return false; // Race condition: another process grabbed it first
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unexpected error while trying to acquire file lock.");
            return false;
        }
    }

    private async Task RunHeartbeatAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(5_000, ct);
                if (ct.IsCancellationRequested) break;

                if (File.Exists(_lockFilePath))
                {
                    var info = BuildLockContent();
                    await File.WriteAllTextAsync(_lockFilePath, info, ct);
                }
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Lock heartbeat error (non-fatal).");
            }
        }
    }

    private static string BuildLockContent() =>
        $"{DateTime.UtcNow:O}|{Environment.MachineName}|{Environment.ProcessId}";

    private void TryDeleteLockFile()
    {
        try { File.Delete(_lockFilePath); }
        catch (Exception ex) { _logger.LogWarning(ex, "Could not delete lock file."); }
    }

    // ── Handle ───────────────────────────────────────────────────────────────

    private sealed class WriteLockHandle : IDisposable
    {
        private readonly Action _onDispose;
        private int _disposed;

        public WriteLockHandle(Action onDispose) => _onDispose = onDispose;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                _onDispose();
        }
    }
}
