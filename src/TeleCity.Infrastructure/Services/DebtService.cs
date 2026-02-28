using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;
using TeleCity.Infrastructure.Data;

namespace TeleCity.Infrastructure.Services;

public class DebtService : IDebtService
{
    private readonly TeleCityDbContext _ctx;
    private readonly ILockService _lock;
    private readonly IBackupService _backup;
    private readonly IAuditService _audit;
    private readonly ILogger<DebtService> _logger;
    private readonly string _dbPath;
    private readonly string _backupFolder;

    public DebtService(
        TeleCityDbContext ctx, ILockService lockService, IBackupService backupService,
        IAuditService auditService, ILogger<DebtService> logger, string dbPath, string backupFolder)
    {
        _ctx = ctx; _lock = lockService; _backup = backupService;
        _audit = auditService; _logger = logger; _dbPath = dbPath; _backupFolder = backupFolder;
    }

    public async Task<List<Debtor>> GetAllDebtorsAsync() =>
        await _ctx.Debtors.AsNoTracking()
            .Include(d => d.Account)
            .ThenInclude(a => a!.Transactions)
            .OrderBy(d => d.Name)
            .ToListAsync();

    public async Task<Debtor> GetOrCreateDebtorAsync(string name, string? contactInfo, int userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var normalizedName = name.Trim().ToLowerInvariant();
        
        // Try to find existing debtor by name (case-insensitive)
        var existingDebtor = await _ctx.Debtors
            .Include(d => d.Account)
            .ThenInclude(a => a!.Transactions)
            .FirstOrDefaultAsync(d => d.Name.ToLower() == normalizedName);

        if (existingDebtor != null)
        {
            return existingDebtor;
        }

        // Create new debtor if not found
        return await CreateDebtorAsync(name, contactInfo, userId);
    }

public async Task<Debtor> CreateDebtorAsync(string name, string? contactInfo, int userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        using var writeLock = await _lock.AcquireWriteLockAsync();
        await _backup.CreateBackupAsync(_dbPath, _backupFolder);

        await using (var tx = await _ctx.Database.BeginTransactionAsync())
        {
            try
            {
                var debtor = new Debtor
                {
                    Name        = name.Trim(),
                    ContactInfo = contactInfo?.Trim(),
                    IsActive    = true,
                    CreatedBy   = userId,
                    CreatedAt   = DateTime.UtcNow
                };
                _ctx.Debtors.Add(debtor);
                await _ctx.SaveChangesAsync();

                // Always create one account per debtor
                var account = new DebtAccount { DebtorId = debtor.DebtorId, CreatedAt = DateTime.UtcNow };
                _ctx.DebtAccounts.Add(account);
                await _ctx.SaveChangesAsync();

                await tx.CommitAsync();
                await _audit.LogAsync(userId, string.Empty, AuditActionType.CreateDebtor, nameof(Debtor),
                    debtor.DebtorId.ToString());
                return debtor;
            }
            catch { await tx.RollbackAsync(); throw; }
        }
    }

    public async Task<Debtor> UpdateDebtorAsync(int debtorId, string name, string? contactInfo, int userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        using var writeLock = await _lock.AcquireWriteLockAsync();
        await _backup.CreateBackupAsync(_dbPath, _backupFolder);

        await using (var tx = await _ctx.Database.BeginTransactionAsync())
        {
            try
            {
                var debtor = await _ctx.Debtors.FindAsync(debtorId)
                    ?? throw new InvalidOperationException($"Schuldner mit ID {debtorId} nicht gefunden.");

                var oldName = debtor.Name;
                var oldContactInfo = debtor.ContactInfo;

                debtor.Name = name.Trim();
                debtor.ContactInfo = contactInfo?.Trim();

                await _ctx.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(userId, string.Empty, AuditActionType.UpdateDebtor, nameof(Debtor),
                    debtor.DebtorId.ToString(), null, new { oldName, oldContactInfo }, new { debtor.Name, debtor.ContactInfo });

                // Return updated debtor with account
                return await _ctx.Debtors
                    .Include(d => d.Account)
                    .ThenInclude(a => a!.Transactions)
                    .FirstAsync(d => d.DebtorId == debtorId);
            }
            catch { await tx.RollbackAsync(); throw; }
        }
    }

    public Task<DebtTransaction> IssueDebtAsync(int debtorId, DateTime date, long amountCents, string? note, int userId) =>
        AddTransactionAsync(debtorId, date, DebtTransactionType.Issue, amountCents, note, userId, AuditActionType.CreateDebt);

    public Task<DebtTransaction> RepayDebtAsync(int debtorId, DateTime date, long amountCents, string? note, int userId) =>
        AddTransactionAsync(debtorId, date, DebtTransactionType.Repayment, amountCents, note, userId, AuditActionType.RepayDebt);

    public async Task<DebtTransaction> MarkPaidAsync(int debtorId, DateTime date, string? note, int userId)
    {
        var balance = await GetOutstandingBalanceAsync(debtorId);
        if (balance <= 0)
            throw new InvalidOperationException("Kein offener Saldo vorhanden.");

        return await AddTransactionAsync(debtorId, date, DebtTransactionType.PaidBalance, balance, note, userId, AuditActionType.MarkDebtPaid);
    }

    public Task<DebtTransaction> AddCorrectionAsync(int debtorId, DateTime date, long amountCents, string? note, int userId) =>
        AddTransactionAsync(debtorId, date, DebtTransactionType.Correction, amountCents, note, userId, AuditActionType.CorrectDebt);

    public async Task<long> GetOutstandingBalanceAsync(int debtorId)
    {
        var account = await _ctx.DebtAccounts.AsNoTracking()
            .Include(a => a.Transactions)
            .FirstOrDefaultAsync(a => a.DebtorId == debtorId);
        return account?.OutstandingBalanceCents ?? 0;
    }

    public async Task<List<DebtTransaction>> GetTransactionHistoryAsync(int debtorId) =>
        await _ctx.DebtTransactions.AsNoTracking()
            .Where(t => t.DebtorId == debtorId)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.TxId)
            .ToListAsync();

    public async Task<long> GetTotalIssuedForDateAsync(DateTime date)
    {
        var d = date.Date;
        return await _ctx.DebtTransactions
            .Where(t => t.Date.Date == d && t.Type == DebtTransactionType.Issue)
            .SumAsync(t => t.AmountCents);
    }

    public async Task<long> GetTotalRepaidForDateAsync(DateTime date)
    {
        var d = date.Date;
        return await _ctx.DebtTransactions
            .Where(t => t.Date.Date == d && t.Type == DebtTransactionType.Repayment)
            .SumAsync(t => t.AmountCents);
    }

    // ── Core write ────────────────────────────────────────────────────────────

    private async Task<DebtTransaction> AddTransactionAsync(
        int debtorId, DateTime date, DebtTransactionType type, long amountCents,
        string? note, int userId, AuditActionType auditAction)
    {
        if (amountCents == 0 && type != DebtTransactionType.Correction)
            throw new ArgumentException("Betrag darf nicht null sein.");

        var account = await _ctx.DebtAccounts.FirstOrDefaultAsync(a => a.DebtorId == debtorId);
        
        // If account doesn't exist, create one
        if (account == null)
        {
            account = new DebtAccount 
            { 
                DebtorId = debtorId, 
                CreatedAt = DateTime.UtcNow 
            };
            _ctx.DebtAccounts.Add(account);
            await _ctx.SaveChangesAsync();
        }

        using var writeLock = await _lock.AcquireWriteLockAsync();
        await _backup.CreateBackupAsync(_dbPath, _backupFolder);

        await using (var tx = await _ctx.Database.BeginTransactionAsync())
        {
            try
            {
                var txRecord = new DebtTransaction
                {
                    DebtorId      = debtorId,
                    DebtAccountId = account.DebtAccountId,
                    Date          = date.Date,
                    Type          = type,
                    AmountCents   = amountCents,
                    Note          = note?.Trim(),
                    CreatedBy     = userId,
                    CreatedAt     = DateTime.UtcNow
                };
                _ctx.DebtTransactions.Add(txRecord);
                await _ctx.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(userId, string.Empty, auditAction, nameof(DebtTransaction),
                    txRecord.TxId.ToString(), amountCents, null, new { type = type.ToString(), amountCents, debtorId });

                return txRecord;
            }
            catch { await tx.RollbackAsync(); throw; }
        }
    }
}
