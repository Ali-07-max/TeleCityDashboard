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

    public async Task<DailyRecord?> GetByDateAsync(DateTime date, bool asNoTracking = true)
    {
        var d = date.Date;
        var query = _ctx.DailyRecords
            .Include(r => r.CompanyBalances)
            .ThenInclude(cb => cb.Company)
            .Where(r => r.Date == d && r.Status == RecordStatus.Active)
            .OrderByDescending(r => r.CreatedAt);
        
        if (asNoTracking)
            return await query.AsNoTracking().FirstOrDefaultAsync();
        
        return await query.FirstOrDefaultAsync();
    }

    public async Task<List<DailyRecord>> GetByMonthAsync(int year, int month)
    {
        var start = new DateTime(year, month, 1);
        var end   = start.AddMonths(1);
        
        _logger.LogInformation("GetByMonthAsync: Loading records for {Year}-{Month}", year, month);
        
        var records = await _ctx.DailyRecords
            .Include(r => r.CompanyBalances)
            .ThenInclude(cb => cb.Company)
            .AsNoTracking()
            .Where(r => r.Date >= start && r.Date < end && r.Status == RecordStatus.Active)
            .OrderBy(r => r.Date)
            .ToListAsync();
            
        _logger.LogInformation("GetByMonthAsync: Loaded {Count} records", records.Count);
        
        // Log company balances for each record
        foreach (var record in records)
        {
            var balanceCount = record.CompanyBalances?.Count ?? 0;
            _logger.LogDebug("Record {Date}: {BalanceCount} company balances", 
                record.Date.ToString("yyyy-MM-dd"), balanceCount);
            
            if (record.CompanyBalances != null)
            {
                foreach (var balance in record.CompanyBalances)
                {
                    _logger.LogDebug("  Company {CompanyId}: Income={Income}, Expense={Expense}", 
                        balance.CompanyId, balance.IncomeCents, balance.ExpenseCents);
                }
            }
        }
        
        return records;
    }

    public async Task<DailyRecord> SaveRecordAsync(DailyRecord record, int userId)
    {
        // Enforce write guard
        using var writeLock = await _lock.AcquireWriteLockAsync();
        await _backup.CreateBackupAsync(_dbPath, _backupFolder);

        // Get existing record WITH tracking since we need to update it
        var existing = await _ctx.DailyRecords
            .Include(r => r.CompanyBalances)
            .FirstOrDefaultAsync(r => r.Date == record.Date && r.Status == RecordStatus.Active);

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
                    
                    // Remove existing company balances (they belong to the old record)
                    _ctx.DailyRecordCompanyBalances.RemoveRange(existing.CompanyBalances);
                    existing.CompanyBalances.Clear();
                    
                    _ctx.DailyRecords.Update(existing);
                    record.RevisionGroupId = existing.RevisionGroupId;
                }
                else
                {
                    record.RevisionGroupId = Guid.NewGuid();
                }

                // Create new company balances with fresh entities (no tracking)
                var newBalances = new List<DailyRecordCompanyBalance>();
                if (record.CompanyBalances?.Count > 0)
                {
                    // First, check if we have any companies in the database at all
                    var totalCompanies = await _ctx.Companies.CountAsync();
                    _logger.LogInformation("Total companies in database: {Count}", totalCompanies);
                    
                    _logger.LogInformation("Processing {Count} company balances", record.CompanyBalances.Count);
                    
                    foreach (var balance in record.CompanyBalances)
                    {
                        _logger.LogDebug("Creating balance for CompanyId={CompanyId}, Income={Income}, Expense={Expense}", 
                            balance.CompanyId, balance.IncomeCents, balance.ExpenseCents);
                        
                        // Load the Company entity to satisfy the required navigation property
                        var company = await _ctx.Companies.FindAsync(balance.CompanyId);
                        if (company == null)
                        {
                            _logger.LogError("Company with ID {CompanyId} not found!", balance.CompanyId);
                            throw new InvalidOperationException($"Company with ID {balance.CompanyId} not found");
                        }
                        
                        _logger.LogDebug("Found company: {CompanyName}", company.Name);
                        
                        newBalances.Add(new DailyRecordCompanyBalance
                        {
                            CompanyId = balance.CompanyId,
                            IncomeCents = balance.IncomeCents,
                            ExpenseCents = balance.ExpenseCents,
                            Company = company  // Set the navigation property
                        });
                    }
                }
                record.CompanyBalances = newBalances;
                
                _logger.LogInformation("Created {Count} new company balance entities", newBalances.Count);

                _logger.LogInformation("Adding DailyRecord to context (cascading balances) and saving...");
                
                // Set the DailyRecordId on all balances before saving
                foreach (var balance in newBalances)
                {
                    balance.DailyRecordId = record.DailyRecordId;
                }
                
                // Add the record - EF Core will cascade insert the balances
                _ctx.DailyRecords.Add(record);
                
                try
                {
                    await _ctx.SaveChangesAsync();
                    _logger.LogInformation("DailyRecord saved successfully with {Count} company balances. New Record ID: {Id}", 
                        newBalances.Count, record.DailyRecordId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "ERROR: Failed to save DailyRecord with company balances. Inner: {Inner}", ex.InnerException?.Message);
                    throw;
                }
                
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
                _logger.LogError(ex, "Failed to save DailyRecord for {Date}. Inner Exception: {InnerException}", 
                    record.Date.Date, ex.InnerException?.Message ?? "None");
                
                // Log additional details for debugging
                if (ex.InnerException != null)
                {
                    _logger.LogError("Inner Exception Type: {Type}, Message: {Message}", 
                        ex.InnerException.GetType().Name, ex.InnerException.Message);
                }
                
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



