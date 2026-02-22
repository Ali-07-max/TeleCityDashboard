using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;
using TeleCity.Infrastructure.Data;

namespace TeleCity.Infrastructure.Services;

public class FundService : IFundService
{
    private readonly TeleCityDbContext _ctx;
    private readonly ILockService _lock;
    private readonly IBackupService _backup;
    private readonly IAuditService _audit;
    private readonly ILogger<FundService> _logger;
    private readonly string _dbPath;
    private readonly string _backupFolder;

    public FundService(
        TeleCityDbContext ctx, ILockService lockService, IBackupService backupService,
        IAuditService auditService, ILogger<FundService> logger, string dbPath, string backupFolder)
    {
        _ctx = ctx; _lock = lockService; _backup = backupService;
        _audit = auditService; _logger = logger; _dbPath = dbPath; _backupFolder = backupFolder;
    }

    public async Task<List<FundAccount>> GetAllAccountsAsync() =>
        await _ctx.FundAccounts.AsNoTracking()
            .Include(a => a.Transactions)
            .Where(a => a.IsActive)
            .OrderBy(a => a.PersonName)
            .ToListAsync();

    public async Task<FundAccount> CreateAccountAsync(string personName, string? contactInfo, int userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(personName);

        using var writeLock = await _lock.AcquireWriteLockAsync();
        await _backup.CreateBackupAsync(_dbPath, _backupFolder);

        await using (var tx = await _ctx.Database.BeginTransactionAsync())
        {
            try
            {
                var account = new FundAccount
                {
                    PersonName  = personName.Trim(),
                    ContactInfo = contactInfo?.Trim(),
                    IsActive    = true,
                    CreatedBy   = userId,
                    CreatedAt   = DateTime.UtcNow
                };
                _ctx.FundAccounts.Add(account);
                await _ctx.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(userId, string.Empty, AuditActionType.CreateFundAccount,
                    nameof(FundAccount), account.FundAccountId.ToString());
                return account;
            }
            catch { await tx.RollbackAsync(); throw; }
        }
    }

    public async Task<FundTransaction> AddTransactionAsync(
        int fundAccountId, DateTime date, FundTransactionType type, long amountCents, string? note, int userId)
    {
        if (amountCents == 0 && type != FundTransactionType.Correction)
            throw new ArgumentException("Betrag darf nicht null sein.");

        using var writeLock = await _lock.AcquireWriteLockAsync();
        await _backup.CreateBackupAsync(_dbPath, _backupFolder);

        await using (var tx = await _ctx.Database.BeginTransactionAsync())
        {
            try
            {
                var txRecord = new FundTransaction
                {
                    FundAccountId = fundAccountId,
                    Date          = date.Date,
                    Type          = type,
                    AmountCents   = amountCents,
                    Note          = note?.Trim(),
                    CreatedBy     = userId,
                    CreatedAt     = DateTime.UtcNow
                };
                _ctx.FundTransactions.Add(txRecord);
                await _ctx.SaveChangesAsync();
                await tx.CommitAsync();

                await _audit.LogAsync(userId, string.Empty, AuditActionType.CreateFundTransaction,
                    nameof(FundTransaction), txRecord.TxId.ToString(), amountCents,
                    null, new { type = type.ToString(), amountCents, fundAccountId });
                return txRecord;
            }
            catch { await tx.RollbackAsync(); throw; }
        }
    }

    public async Task<long> GetCurrentBalanceAsync(int fundAccountId)
    {
        var account = await _ctx.FundAccounts.AsNoTracking()
            .Include(a => a.Transactions)
            .FirstOrDefaultAsync(a => a.FundAccountId == fundAccountId);
        return account?.CurrentBalanceCents ?? 0;
    }

    public async Task<List<FundTransaction>> GetTransactionHistoryAsync(int fundAccountId) =>
        await _ctx.FundTransactions.AsNoTracking()
            .Where(t => t.FundAccountId == fundAccountId)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.TxId)
            .ToListAsync();
}
