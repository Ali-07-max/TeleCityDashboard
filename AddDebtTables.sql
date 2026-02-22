-- ============================================================
-- TeleCity Debt Tables Addition Script
-- ============================================================
-- This script adds the debt management tables to an existing database
-- Run this if you have an older database created before debt management was added
-- ============================================================

PRAGMA foreign_keys = ON;

-- ============================================================
-- Create Debtors table
-- ============================================================
CREATE TABLE IF NOT EXISTS Debtors (
    DebtorId         INTEGER NOT NULL CONSTRAINT PK_Debtors PRIMARY KEY AUTOINCREMENT,
    Name             TEXT    NOT NULL,
    ContactInfo      TEXT,
    IsActive         INTEGER NOT NULL DEFAULT 1,
    CreatedBy        INTEGER NOT NULL,
    CreatedAt        TEXT    NOT NULL DEFAULT (datetime('now'))
);

CREATE INDEX IF NOT EXISTS IX_Debtors_Name ON Debtors(Name);

-- ============================================================
-- Create DebtAccounts table
-- ============================================================
CREATE TABLE IF NOT EXISTS DebtAccounts (
    DebtAccountId   INTEGER NOT NULL CONSTRAINT PK_DebtAccounts PRIMARY KEY AUTOINCREMENT,
    DebtorId        INTEGER NOT NULL,
    CreatedAt       TEXT    NOT NULL DEFAULT (datetime('now')),

    CONSTRAINT FK_DebtAccounts_Debtors_DebtorId
        FOREIGN KEY (DebtorId) REFERENCES Debtors(DebtorId) ON DELETE CASCADE
);

CREATE UNIQUE INDEX IF NOT EXISTS IX_DebtAccounts_DebtorId ON DebtAccounts(DebtorId);

-- ============================================================
-- Create DebtTransactions table
-- ============================================================
CREATE TABLE IF NOT EXISTS DebtTransactions (
    TxId             INTEGER NOT NULL CONSTRAINT PK_DebtTransactions PRIMARY KEY AUTOINCREMENT,
    DebtorId         INTEGER NOT NULL,
    DebtAccountId   INTEGER NOT NULL,
    Date             TEXT    NOT NULL,
    Type             INTEGER NOT NULL,
    AmountCents      INTEGER NOT NULL,
    Note             TEXT,
    CreatedBy        INTEGER NOT NULL,
    CreatedAt        TEXT    NOT NULL DEFAULT (datetime('now')),
    ReferenceTxId   INTEGER,

    CONSTRAINT FK_DebtTransactions_Debtors_DebtorId
        FOREIGN KEY (DebtorId) REFERENCES Debtors(DebtorId) ON DELETE RESTRICT,
    CONSTRAINT FK_DebtTransactions_DebtAccounts_DebtAccountId
        FOREIGN KEY (DebtAccountId) REFERENCES DebtAccounts(DebtAccountId) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS IX_DebtTransactions_DebtorId_Date 
ON DebtTransactions(DebtorId, Date);

-- ============================================================
-- Verify tables were created
-- ============================================================
SELECT name FROM sqlite_master WHERE type='table' AND name IN ('Debtors', 'DebtAccounts', 'DebtTransactions');

-- ============================================================
-- Done!
-- ============================================================
