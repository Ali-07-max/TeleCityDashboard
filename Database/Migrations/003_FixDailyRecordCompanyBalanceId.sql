-- TeleCity Database Migration: Fix DailyRecordCompanyBalance Id column to be AUTOINCREMENT
-- SQLite Database

-- This migration fixes the Id column to be AUTOINCREMENT
-- Run this only once. If you see errors about columns already existing, the migration may have already been applied.

-- First, let's check the current table schema
PRAGMA table_info(DailyRecordCompanyBalances);

-- Create a new table with AUTOINCREMENT on Id (preserving existing data)
CREATE TABLE IF NOT EXISTS DailyRecordCompanyBalances_New (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    DailyRecordId INTEGER NOT NULL,
    CompanyId INTEGER NOT NULL,
    IncomeCents INTEGER NOT NULL DEFAULT 0,
    ExpenseCents INTEGER NOT NULL DEFAULT 0,
    FOREIGN KEY (DailyRecordId) REFERENCES DailyRecords(DailyRecordId) ON DELETE CASCADE,
    FOREIGN KEY (CompanyId) REFERENCES Companies(CompanyId) ON DELETE RESTRICT
);

-- Copy data from old table to new table (only if old table has data)
INSERT OR IGNORE INTO DailyRecordCompanyBalances_New (Id, DailyRecordId, CompanyId, IncomeCents, ExpenseCents)
SELECT Id, DailyRecordId, CompanyId, IncomeCents, ExpenseCents
FROM DailyRecordCompanyBalances;

-- Drop the old table
DROP TABLE IF EXISTS DailyRecordCompanyBalances;

-- Rename the new table to the original name
ALTER TABLE DailyRecordCompanyBalances_New RENAME TO DailyRecordCompanyBalances;

-- Recreate the unique index on DailyRecordId and CompanyId
CREATE UNIQUE INDEX IF NOT EXISTS IX_DailyRecordCompanyBalances_DailyRecordId_CompanyId 
ON DailyRecordCompanyBalances(DailyRecordId, CompanyId);

-- Verify the new schema
PRAGMA table_info(DailyRecordCompanyBalances);
