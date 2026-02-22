using Microsoft.Extensions.Logging;
using TeleCity.Application.Interfaces;

namespace TeleCity.Infrastructure.Backup;

public class BackupService : IBackupService
{
    private readonly ILogger<BackupService> _logger;

    public BackupService(ILogger<BackupService> logger) => _logger = logger;

    /// <summary>Creates a timestamped backup of the database before any write.</summary>
    public async Task<string> CreateBackupAsync(string dbPath, string backupRootFolder)
    {
        if (!File.Exists(dbPath))
        {
            _logger.LogWarning("Backup skipped: DB file not found at {Path}", dbPath);
            return string.Empty;
        }

        var ts        = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        var backupDir = Path.Combine(backupRootFolder, "Backups", ts);
        Directory.CreateDirectory(backupDir);

        var dest = Path.Combine(backupDir, "telecity.db");

        // Also copy WAL and SHM files if they exist
        await CopyIfExistsAsync(dbPath, dest);
        await CopyIfExistsAsync(dbPath + "-wal", dest + "-wal");
        await CopyIfExistsAsync(dbPath + "-shm", dest + "-shm");

        _logger.LogInformation("Backup created at {Dest}", dest);
        return dest;
    }

    public async Task<List<BackupInfo>> GetAvailableBackupsAsync(string backupRootFolder)
    {
        var backupsDir = Path.Combine(backupRootFolder, "Backups");
        if (!Directory.Exists(backupsDir))
            return new List<BackupInfo>();

        var result = new List<BackupInfo>();
        foreach (var dir in Directory.GetDirectories(backupsDir).OrderByDescending(d => d))
        {
            var dbFile = Path.Combine(dir, "telecity.db");
            if (!File.Exists(dbFile)) continue;

            var info = new FileInfo(dbFile);
            result.Add(new BackupInfo(dbFile, info.LastWriteTime, info.Length));
        }

        return await Task.FromResult(result);
    }

    public async Task RestoreBackupAsync(string backupDbPath, string activeDbPath)
    {
        if (!File.Exists(backupDbPath))
            throw new FileNotFoundException($"Backup-Datei nicht gefunden: {backupDbPath}");

        // Safety backup of current (possibly corrupt) DB before restoring
        if (File.Exists(activeDbPath))
        {
            var safetyDir = Path.Combine(
                Path.GetDirectoryName(activeDbPath)!,
                "Backups",
                $"before-restore-{DateTime.Now:yyyy-MM-dd_HH-mm-ss}");
            Directory.CreateDirectory(safetyDir);
            await CopyIfExistsAsync(activeDbPath, Path.Combine(safetyDir, "telecity.db"));
        }

        // Delete WAL/SHM of target before restore
        TryDelete(activeDbPath + "-wal");
        TryDelete(activeDbPath + "-shm");

        // Overwrite
        File.Copy(backupDbPath, activeDbPath, overwrite: true);

        // Restore WAL if present
        await CopyIfExistsAsync(backupDbPath + "-wal", activeDbPath + "-wal");

        _logger.LogInformation("Database restored from {Src} to {Dest}", backupDbPath, activeDbPath);
        await Task.CompletedTask;
    }

    public async Task CleanOldBackupsAsync(string backupRootFolder, int retentionDays)
    {
        var backupsDir = Path.Combine(backupRootFolder, "Backups");
        if (!Directory.Exists(backupsDir)) return;

        var cutoff = DateTime.Now.AddDays(-retentionDays);
        int deleted = 0;

        foreach (var dir in Directory.GetDirectories(backupsDir))
        {
            // Directory name is yyyy-MM-dd_HH-mm-ss
            var dirName = Path.GetFileName(dir);
            if (DateTime.TryParseExact(dirName, "yyyy-MM-dd_HH-mm-ss",
                null, System.Globalization.DateTimeStyles.None, out var dt) && dt < cutoff)
            {
                try
                {
                    Directory.Delete(dir, recursive: true);
                    deleted++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not delete old backup dir {Dir}", dir);
                }
            }
        }

        if (deleted > 0)
            _logger.LogInformation("Cleaned {Count} old backup(s) older than {Days} days.", deleted, retentionDays);

        await Task.CompletedTask;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static async Task CopyIfExistsAsync(string src, string dest)
    {
        if (!File.Exists(src)) return;
        await Task.Run(() => File.Copy(src, dest, overwrite: true));
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }
}
