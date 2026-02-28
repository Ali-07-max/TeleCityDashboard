-- TeleCity Database Migration: Add Companies Table
-- Created for Dynamic Company Management feature
-- SQLite Database

-- Create Companies table
CREATE TABLE IF NOT EXISTS Companies (
    CompanyId INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    DisplayName TEXT NOT NULL,
    Type INTEGER NOT NULL DEFAULT 3,  -- 0=IncomeOnly, 1=ExpenseOnly, 2=Both, 3=Other
    IsActive INTEGER NOT NULL DEFAULT 1,
    DisplayOrder INTEGER NOT NULL DEFAULT 0,
    CreatedAt TEXT NOT NULL DEFAULT (datetime('now'))
);

-- Create index for faster queries
CREATE INDEX IF NOT EXISTS IX_Companies_DisplayOrder ON Companies(DisplayOrder);
CREATE INDEX IF NOT EXISTS IX_Companies_Name ON Companies(Name);
CREATE INDEX IF NOT EXISTS IX_Companies_IsActive ON Companies(IsActive);

-- Create DailyRecordCompanyBalances table (for dynamic company balances per day)
CREATE TABLE IF NOT EXISTS DailyRecordCompanyBalances (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    DailyRecordId INTEGER NOT NULL,
    CompanyId INTEGER NOT NULL,
    AmountCents INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY (DailyRecordId) REFERENCES DailyRecords(DailyRecordId) ON DELETE CASCADE,
    FOREIGN KEY (CompanyId) REFERENCES Companies(CompanyId) ON DELETE CASCADE
);

-- Create index for faster queries
CREATE INDEX IF NOT EXISTS IX_DailyRecordCompanyBalances_DailyRecordId ON DailyRecordCompanyBalances(DailyRecordId);
CREATE INDEX IF NOT EXISTS IX_DailyRecordCompanyBalances_CompanyId ON DailyRecordCompanyBalances(CompanyId);
CREATE UNIQUE INDEX IF NOT EXISTS IX_DailyRecordCompanyBalances_Record_Company 
    ON DailyRecordCompanyBalances(DailyRecordId, CompanyId);

-- Seed default companies (these will be inserted by application code if table is empty)
-- The application will handle seeding on first run
