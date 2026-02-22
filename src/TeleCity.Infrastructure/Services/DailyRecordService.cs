using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;
using TeleCity.Infrastructure.Data;

namespace TeleCity.Infrastructure.Services;

public class DailyRecordService : IDailyRecordService
{
    private readonly TeleCityDbContext _ctx;
    private readonly ILockService _lock;
    private readonly IBackupService _backup;
    private readonly IAuditService _audit;
    private readonly ILogger<DailyRecordService> _logger;
    private readonly string _dbPath;
    private readonly string _backupFolder;

    public DailyRecordService(
        TeleCityDbContext ctx,
        ILockService lockService,
        IBackupService backupService,
        IAuditService auditService,
        ILogger<DailyRecordService> logger,
        string dbPath,
        string backupFolder)
    {
        _ctx          = ctx;
        _lock         = lockService;
        _backup       = backupService;
        _audit        = auditService;
        _logger       = logger;
        _dbPath       = dbPath;
        _backupFolder = backupFolder;
    }

    public async Task<DailyRecord?> GetByDateAsync(DateTime date)
    {
        var d = date.Date;
        return await _ctx.DailyRecords
            .AsNoTracking()
            .Where(r => r.Date == d && r.Status == RecordStatus.Active)
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync();
    }

    public async Task<List<DailyRecord>> GetByMonthAsync(int year, int month)
    {
        var start = new DateTime(year, month, 1);
        var end   = start.AddMonths(1);
        return await _ctx.DailyRecords
            .AsNoTracking()
            .Where(r => r.Date >= start && r.Date < end && r.Status == RecordStatus.Active)
            .OrderBy(r => r.Date)
            .ToListAsync();
    }

    public async Task<DailyRecord> SaveRecordAsync(DailyRecord record, int userId)
    {
        // Enforce write guard
        using var writeLock = await _lock.AcquireWriteLockAsync();
        await _backup.CreateBackupAsync(_dbPath, _backupFolder);

        var existing = await GetByDateAsync(record.Date);
        var before   = existing != null ? SnapshotRecord(existing) : null;

        await using (var tx = await _ctx.Database.BeginTransactionAsync())
        {
            try
            {
                record.ComputeTotal();
                record.ComputeDifference();
                record.CreatedBy  = userId;
                record.CreatedAt  = DateTime.UtcNow;
                record.Status     = RecordStatus.Active;

                if (existing != null)
                {
                    // Soft-replace: mark old row as corrected, preserve revision group
                    existing.Status    = RecordStatus.Corrected;
                    existing.UpdatedBy = userId;
                    existing.UpdatedAt = DateTime.UtcNow;
                    _ctx.DailyRecords.Update(existing);

                    record.RevisionGroupId = existing.RevisionGroupId;
                }
                else
                {
                    record.RevisionGroupId = Guid.NewGuid();
                }

                _ctx.DailyRecords.Add(record);
                await _ctx.SaveChangesAsync();
                await tx.CommitAsync();

                var action = existing == null ? AuditActionType.CreateRecord : AuditActionType.UpdateRecord;
                await _audit.LogAsync(userId, string.Empty, action, nameof(DailyRecord),
                    record.DailyRecordId.ToString(), record.TotalCents, before, SnapshotRecord(record));

                _logger.LogInformation("DailyRecord {Action} for {Date} by user {UserId}", action, record.Date.Date, userId);
                return record;
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                _logger.LogError(ex, "Failed to save DailyRecord for {Date}", record.Date.Date);
                throw;
            }
        }
    }

    public async Task<DailyRecord> CancelRecordAsync(int recordId, int userId)
    {
        using var writeLock = await _lock.AcquireWriteLockAsync();
        await _backup.CreateBackupAsync(_dbPath, _backupFolder);

        var record = await _ctx.DailyRecords.FindAsync(recordId)
            ?? throw new InvalidOperationException($"Eintrag {recordId} nicht gefunden.");

        var before = SnapshotRecord(record);

        await using (var tx = await _ctx.Database.BeginTransactionAsync())
        {
            try
            {
                record.Status    = RecordStatus.Cancelled;
                record.UpdatedBy = userId;
                record.UpdatedAt = DateTime.UtcNow;
                await _ctx.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(userId, string.Empty, AuditActionType.CancelRecord,
                    nameof(DailyRecord), recordId.ToString(), null, before, SnapshotRecord(record));

                return record;
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                _logger.LogError(ex, "Failed to cancel DailyRecord {Id}", recordId);
                throw;
            }
        }
    }

    // ── Snapshot helper ───────────────────────────────────────────────────────

    private static object SnapshotRecord(DailyRecord r) => new
    {
        r.DailyRecordId, Date = r.Date.Date.ToString("yyyy-MM-dd"),
        r.DemcomIncomeCents,  r.DemcomExpenseCents,
        r.ATGIncomeCents,     r.ATGExpenseCents,
        r.WesternUnionCents,  r.MoneyGramCents, r.RIACents,
        r.SonstigeCents,      r.TelfazCents,
        r.AusgabenCents,      r.SchuldenCents, r.SchuldnerInfo,
        r.EcPaymentsCents,    r.KaaseCents, r.TotalCents,
        Status = r.Status.ToString()
    };
}
