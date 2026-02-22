-- TeleCity SQLite Database Table Creation Script (SQLite-valid)
-- Notes:
-- 1) SQLite does NOT support inline "CONSTRAINT ... FOREIGN KEY (...)" on the column.
--    All FKs below are written as table-level constraints.
-- 2) Put PRAGMAs at the TOP so they take effect in the same session.

-- ============================================
-- SQLite PRAGMAs (recommended)
-- ============================================
PRAGMA foreign_keys = ON;
PRAGMA journal_mode = WAL;
PRAGMA busy_timeout = 5000;
PRAGMA synchronous = NORMAL;
PRAGMA wal_autocheckpoint = 1000;
PRAGMA cache_size = -8000;

-- ============================================
-- Users
-- ============================================
CREATE TABLE IF NOT EXISTS Users (
    UserId        INTEGER NOT NULL CONSTRAINT PK_Users PRIMARY KEY AUTOINCREMENT,
    Username      TEXT    NOT NULL CONSTRAINT AK_Users_Username UNIQUE,
    PasswordHash  TEXT    NOT NULL,
    Role          INTEGER NOT NULL DEFAULT 0,
    IsActive      INTEGER NOT NULL DEFAULT 1,
    CreatedAt     TEXT    NOT NULL DEFAULT (datetime('now'))
);

CREATE INDEX IF NOT EXISTS IX_Users_Username ON Users(Username);

-- ============================================
-- DailyRecords
-- ============================================
CREATE TABLE IF NOT EXISTS DailyRecords (
    DailyRecordId        INTEGER NOT NULL CONSTRAINT PK_DailyRecords PRIMARY KEY AUTOINCREMENT,
    Date                 TEXT    NOT NULL,

    DemcomIncomeCents    INTEGER NOT NULL DEFAULT 0,
    DemcomExpenseCents   INTEGER NOT NULL DEFAULT 0,
    ATGIncomeCents       INTEGER NOT NULL DEFAULT 0,
    ATGExpenseCents      INTEGER NOT NULL DEFAULT 0,
    WesternUnionCents    INTEGER NOT NULL DEFAULT 0,
    MoneyGramCents       INTEGER NOT NULL DEFAULT 0,
    RIACents             INTEGER NOT NULL DEFAULT 0,
    SonstigeCents        INTEGER NOT NULL DEFAULT 0,
    TelfazCents          INTEGER NOT NULL DEFAULT 0,
    AusgabenCents        INTEGER NOT NULL DEFAULT 0,
    SchuldenCents        INTEGER NOT NULL DEFAULT 0,

    SchuldnerInfo        TEXT    NOT NULL DEFAULT '',
    EcPaymentsCents      INTEGER NOT NULL DEFAULT 0,
    KaaseCents           INTEGER NOT NULL DEFAULT 0,
    TotalCents           INTEGER NOT NULL DEFAULT 0,
    DifferenceCents      INTEGER NOT NULL DEFAULT 0,

    Status               INTEGER NOT NULL DEFAULT 0,
    RevisionGroupId      TEXT    NOT NULL,

    CreatedBy            INTEGER NOT NULL,
    CreatedAt            TEXT    NOT NULL DEFAULT (datetime('now')),
    UpdatedBy            INTEGER,
    UpdatedAt            TEXT
);

CREATE INDEX IF NOT EXISTS IX_DailyRecords_Date_Status ON DailyRecords(Date, Status);

-- ============================================
-- Debtors
-- ============================================
CREATE TABLE IF NOT EXISTS Debtors (
    DebtorId     INTEGER NOT NULL CONSTRAINT PK_Debtors PRIMARY KEY AUTOINCREMENT,
    Name         TEXT    NOT NULL,
    ContactInfo  TEXT,
    IsActive     INTEGER NOT NULL DEFAULT 1,
    CreatedBy    INTEGER NOT NULL,
    CreatedAt    TEXT    NOT NULL DEFAULT (datetime('now'))
);

CREATE INDEX IF NOT EXISTS IX_Debtors_Name ON Debtors(Name);

-- ============================================
-- DebtAccounts
-- ============================================
CREATE TABLE IF NOT EXISTS DebtAccounts (
    DebtAccountId  INTEGER NOT NULL CONSTRAINT PK_DebtAccounts PRIMARY KEY AUTOINCREMENT,
    DebtorId       INTEGER NOT NULL,
    CreatedAt      TEXT    NOT NULL DEFAULT (datetime('now')),

    CONSTRAINT FK_DebtAccounts_Debtors_DebtorId
        FOREIGN KEY (DebtorId) REFERENCES Debtors(DebtorId) ON DELETE CASCADE
);

CREATE UNIQUE INDEX IF NOT EXISTS IX_DebtAccounts_DebtorId ON DebtAccounts(DebtorId);

-- ============================================
-- DebtTransactions
-- ============================================
CREATE TABLE IF NOT EXISTS DebtTransactions (
    TxId          INTEGER NOT NULL CONSTRAINT PK_DebtTransactions PRIMARY KEY AUTOINCREMENT,
    DebtorId      INTEGER NOT NULL,
    DebtAccountId INTEGER NOT NULL,

    Date          TEXT    NOT NULL,
    Type          INTEGER NOT NULL,
    AmountCents   INTEGER NOT NULL,
    Note          TEXT,
    CreatedBy     INTEGER NOT NULL,
    CreatedAt     TEXT    NOT NULL DEFAULT (datetime('now')),
    ReferenceTxId INTEGER,

    CONSTRAINT FK_DebtTransactions_Debtors_DebtorId
        FOREIGN KEY (DebtorId) REFERENCES Debtors(DebtorId) ON DELETE RESTRICT,

    CONSTRAINT FK_DebtTransactions_DebtAccounts_DebtAccountId
        FOREIGN KEY (DebtAccountId) REFERENCES DebtAccounts(DebtAccountId) ON DELETE CASCADE

    -- If you want ReferenceTxId to link to another transaction, uncomment this:
    -- ,CONSTRAINT FK_DebtTransactions_ReferenceTxId
    --     FOREIGN KEY (ReferenceTxId) REFERENCES DebtTransactions(TxId) ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS IX_DebtTransactions_DebtorId_Date
ON DebtTransactions(DebtorId, Date);

-- ============================================
-- FundAccounts
-- ============================================
CREATE TABLE IF NOT EXISTS FundAccounts (
    FundAccountId  INTEGER NOT NULL CONSTRAINT PK_FundAccounts PRIMARY KEY AUTOINCREMENT,
    PersonName     TEXT    NOT NULL,
    ContactInfo    TEXT,
    IsActive       INTEGER NOT NULL DEFAULT 1,
    CreatedBy      INTEGER NOT NULL,
    CreatedAt      TEXT    NOT NULL DEFAULT (datetime('now'))
);

CREATE INDEX IF NOT EXISTS IX_FundAccounts_PersonName ON FundAccounts(PersonName);

-- ============================================
-- FundTransactions
-- ============================================
CREATE TABLE IF NOT EXISTS FundTransactions (
    TxId          INTEGER NOT NULL CONSTRAINT PK_FundTransactions PRIMARY KEY AUTOINCREMENT,
    FundAccountId INTEGER NOT NULL,

    Date          TEXT    NOT NULL,
    Type          INTEGER NOT NULL,
    AmountCents   INTEGER NOT NULL,
    Note          TEXT,
    CreatedBy     INTEGER NOT NULL,
    CreatedAt     TEXT    NOT NULL DEFAULT (datetime('now')),

    CONSTRAINT FK_FundTransactions_FundAccounts_FundAccountId
        FOREIGN KEY (FundAccountId) REFERENCES FundAccounts(FundAccountId) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS IX_FundTransactions_FundAccountId_Date
ON FundTransactions(FundAccountId, Date);

-- ============================================
-- AuditLogs
-- ============================================
CREATE TABLE IF NOT EXISTS AuditLogs (
    LogId          INTEGER NOT NULL CONSTRAINT PK_AuditLogs PRIMARY KEY AUTOINCREMENT,
    UserId         INTEGER NOT NULL,

    Role           TEXT    NOT NULL,
    DeviceName     TEXT    NOT NULL,
    ActionType     INTEGER NOT NULL,
    EntityType     TEXT    NOT NULL,
    EntityId       TEXT,
    AmountCents    INTEGER,
    BeforeJson     TEXT,
    AfterJson      TEXT,

    CreatedAtUtc   TEXT    NOT NULL DEFAULT (datetime('now')),
    CreatedAtLocal TEXT    NOT NULL DEFAULT (datetime('now', 'localtime')),

    CONSTRAINT FK_AuditLogs_Users_UserId
        FOREIGN KEY (UserId) REFERENCES Users(UserId) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS IX_AuditLogs_CreatedAtUtc ON AuditLogs(CreatedAtUtc);
CREATE INDEX IF NOT EXISTS IX_AuditLogs_UserId ON AuditLogs(UserId);

-- ============================================
-- AppSettings
-- ============================================
CREATE TABLE IF NOT EXISTS AppSettings (
    AppSettingId INTEGER NOT NULL CONSTRAINT PK_AppSettings PRIMARY KEY AUTOINCREMENT,
    Key          TEXT    NOT NULL CONSTRAINT AK_AppSettings_Key UNIQUE,
    Value        TEXT    NOT NULL DEFAULT ''
);