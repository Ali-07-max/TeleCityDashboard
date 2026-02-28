namespace TeleCity.Domain.Enums;

public enum UserRole
{
    Staff = 0,
    Owner = 1
}

public enum RecordStatus
{
    Active = 0,
    Corrected = 1,
    Cancelled = 2
}

public enum DebtTransactionType
{
    Issue = 0,
    Repayment = 1,
    PaidBalance = 2,
    Correction = 3
}

public enum FundTransactionType
{
    Receive = 0,
    Return = 1,
    Correction = 2
}

public enum AuditActionType
{
    Login = 0,
    Logout = 1,
    CreateRecord = 2,
    UpdateRecord = 3,
    CancelRecord = 4,
    CreateDebt = 5,
    RepayDebt = 6,
    MarkDebtPaid = 7,
    CorrectDebt = 8,
    CreateFundAccount = 9,
    CreateFundTransaction = 10,
    ExportExcel = 11,
    ExportPdf = 12,
    ImportData = 13,
    BackupCreated = 14,
    RestorePerformed = 15,
    UserCreated = 16,
    UserUpdated = 17,
    SettingsChanged = 18,
    CreateDebtor = 19,
    UpdateDebtor = 20
}
