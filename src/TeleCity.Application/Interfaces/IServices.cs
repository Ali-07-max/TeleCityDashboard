using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;

namespace TeleCity.Application.Interfaces;

// ─── Daily Records ──────────────────────────────────────────────────────────

public interface IDailyRecordService
{
    Task<DailyRecord?> GetByDateAsync(DateTime date, bool asNoTracking = true);
    Task<List<DailyRecord>> GetByMonthAsync(int year, int month);
    Task<DailyRecord> SaveRecordAsync(DailyRecord record, int userId);
    Task<DailyRecord> CancelRecordAsync(int recordId, int userId);
}

// ─── Debt Management ────────────────────────────────────────────────────────

public interface IDebtService
{
    Task<List<Debtor>> GetAllDebtorsAsync();
    Task<Debtor> CreateDebtorAsync(string name, string? contactInfo, int userId);
    Task<Debtor> GetOrCreateDebtorAsync(string name, string? contactInfo, int userId);
    Task<Debtor> UpdateDebtorAsync(int debtorId, string name, string? contactInfo, int userId);
    Task<DebtTransaction> IssueDebtAsync(int debtorId, DateTime date, long amountCents, string? note, int userId);
    Task<DebtTransaction> RepayDebtAsync(int debtorId, DateTime date, long amountCents, string? note, int userId);
    Task<DebtTransaction> MarkPaidAsync(int debtorId, DateTime date, string? note, int userId);
    Task<DebtTransaction> AddCorrectionAsync(int debtorId, DateTime date, long amountCents, string? note, int userId);
    Task<long> GetOutstandingBalanceAsync(int debtorId);
    Task<List<DebtTransaction>> GetTransactionHistoryAsync(int debtorId);
    Task<long> GetTotalIssuedForDateAsync(DateTime date);
    Task<long> GetTotalRepaidForDateAsync(DateTime date);
}

// ─── Customer Funds ─────────────────────────────────────────────────────────

public interface IFundService
{
    Task<List<FundAccount>> GetAllAccountsAsync();
    Task<FundAccount> CreateAccountAsync(string personName, string? contactInfo, int userId);
    Task<FundTransaction> AddTransactionAsync(int fundAccountId, DateTime date, FundTransactionType type, long amountCents, string? note, int userId);
    Task<long> GetCurrentBalanceAsync(int fundAccountId);
    Task<List<FundTransaction>> GetTransactionHistoryAsync(int fundAccountId);
}

// ─── Users ──────────────────────────────────────────────────────────────────

public interface IUserService
{
    Task<User?> AuthenticateAsync(string username, string password);
    Task<User> CreateUserAsync(string username, string password, UserRole role, int createdBy);
    Task UpdateUserAsync(int userId, string? newUsername, string? newPassword, bool? isActive, int updatedBy);
    Task<List<User>> GetAllUsersAsync();
    Task<bool> AnyUserExistsAsync();
}

// ─── Audit ──────────────────────────────────────────────────────────────────

public interface IAuditService
{
    Task LogAsync(
        int userId,
        string role,
        AuditActionType actionType,
        string entityType,
        string? entityId = null,
        long? amountCents = null,
        object? before = null,
        object? after = null);

    Task<List<AuditLog>> GetLogsAsync(
        DateTime? from,
        DateTime? to,
        string? username,
        AuditActionType? actionType,
        int maxRows = 500);
}

// ─── Export ─────────────────────────────────────────────────────────────────

public interface IExcelExportService
{
    Task<string> ExportMonthlyAsync(int year, int month, string exportRootFolder);
}

public interface IPdfExportService
{
    Task<string> ExportMonthlyAsync(int year, int month, string exportRootFolder);
}

// ─── Backup ─────────────────────────────────────────────────────────────────

public interface IBackupService
{
    Task<string> CreateBackupAsync(string dbPath, string backupFolder);
    Task<List<BackupInfo>> GetAvailableBackupsAsync(string backupFolder);
    Task RestoreBackupAsync(string backupPath, string dbPath);
    Task CleanOldBackupsAsync(string backupFolder, int retentionDays);
}

public record BackupInfo(string FilePath, DateTime CreatedAt, long FileSizeBytes)
{
    public string DisplayName => $"{CreatedAt:dd.MM.yyyy  HH:mm:ss}  ({FileSizeBytes / 1024} KB)";
}

// ─── Lock ────────────────────────────────────────────────────────────────────

public interface ILockService
{
    /// <summary>Acquire the application-level single-writer lock.
    /// Dispose the returned handle to release.</summary>
    Task<IDisposable> AcquireWriteLockAsync(CancellationToken ct = default);
    bool IsLocked { get; }
}

// ─── Settings ────────────────────────────────────────────────────────────────

public interface ISettingsService
{
    string OneDriveFolderPath { get; }
    int BackupRetentionDays { get; }
    int LockTimeoutSeconds { get; }
    bool ShowAllDaysInMonth { get; }
    void Save(string oneDrivePath, int retentionDays, int lockTimeout, bool showAllDays);
}

// ─── Company Management ──────────────────────────────────────────────────────

public interface ICompanyService
{
    Task<List<Company>> GetAllCompaniesAsync();
    Task<List<Company>> GetActiveCompaniesAsync();
    Task<Company> CreateCompanyAsync(string name, string displayName, CompanyType type, int displayOrder, int userId);
    Task<Company> UpdateCompanyAsync(int companyId, string name, string displayName, CompanyType type, bool isActive, int displayOrder, int userId);
    Task DeleteCompanyAsync(int companyId, int userId);
    Task MoveCompanyUpAsync(int companyId, int userId);
    Task MoveCompanyDownAsync(int companyId, int userId);
}
