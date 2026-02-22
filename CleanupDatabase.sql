-- ============================================================
-- TeleCity Database Cleanup Script
-- ============================================================
-- This script cleans up all data EXCEPT Users table
-- Run this to reset the database while keeping user accounts
-- ============================================================

-- Enable foreign keys
PRAGMA foreign_keys = ON;

-- ============================================================
-- Step 1: Delete data from tables with foreign keys first
-- ============================================================

-- Delete DebtTransactions (depends on DebtAccounts and Debtors)
DELETE FROM DebtTransactions;

-- Delete DebtAccounts (depends on Debtors)
DELETE FROM DebtAccounts;

-- Delete Debtors
DELETE FROM Debtors;

-- Delete FundTransactions (depends on FundAccounts)
DELETE FROM FundTransactions;

-- Delete FundAccounts
DELETE FROM FundAccounts;

-- Delete DailyRecords
DELETE FROM DailyRecords;

-- Delete AuditLogs
DELETE FROM AuditLogs;

-- Delete AppSettings (keep the table but remove all settings)
DELETE FROM AppSettings;

-- ============================================================
-- Step 2: Reset auto-increment counters (optional)
-- ============================================================
-- This resets the primary key sequence so new records start from 1
-- Uncomment these if you want to reset IDs

-- RESET SEQUENCE FOR DailyRecords;
-- DELETE FROM sqlite_sequence WHERE name = 'DailyRecords';

-- RESET SEQUENCE FOR Debtors;
-- DELETE FROM sqlite_sequence WHERE name = 'Debtors';

-- RESET SEQUENCE FOR DebtAccounts;
-- DELETE FROM sqlite_sequence WHERE name = 'DebtAccounts';

-- RESET SEQUENCE FOR DebtTransactions;
-- DELETE FROM sqlite_sequence WHERE name = 'DebtTransactions';

-- RESET SEQUENCE FOR FundAccounts;
-- DELETE FROM sqlite_sequence WHERE name = 'FundAccounts';

-- RESET SEQUENCE FOR FundTransactions;
-- DELETE FROM sqlite_sequence WHERE name = 'FundTransactions';

-- RESET SEQUENCE FOR AuditLogs;
-- DELETE FROM sqlite_sequence WHERE name = 'AuditLogs';

-- RESET SEQUENCE FOR AppSettings;
-- DELETE FROM sqlite_sequence WHERE name = 'AppSettings';

-- ============================================================
-- Step 3: Verify cleanup
-- ============================================================
-- Check remaining record counts

SELECT 'Users (should have data)' AS TableName, COUNT(*) AS RecordCount FROM Users;
SELECT 'DailyRecords (should be 0)' AS TableName, COUNT(*) AS RecordCount FROM DailyRecords;
SELECT 'Debtors (should be 0)' AS TableName, COUNT(*) AS RecordCount FROM Debtors;
SELECT 'DebtAccounts (should be 0)' AS TableName, COUNT(*) AS RecordCount FROM DebtAccounts;
SELECT 'DebtTransactions (should be 0)' AS TableName, COUNT(*) AS RecordCount FROM DebtTransactions;
SELECT 'FundAccounts (should be 0)' AS TableName, COUNT(*) AS RecordCount FROM FundAccounts;
SELECT 'FundTransactions (should be 0)' AS TableName, COUNT(*) AS RecordCount FROM FundTransactions;
SELECT 'AuditLogs (should be 0)' AS TableName, COUNT(*) AS RecordCount FROM AuditLogs;
SELECT 'AppSettings (should be 0)' AS TableName, COUNT(*) AS RecordCount FROM AppSettings;

-- ============================================================
-- Done!
-- ============================================================
-- The database has been cleaned up.
-- All user accounts remain intact.
-- ============================================================
