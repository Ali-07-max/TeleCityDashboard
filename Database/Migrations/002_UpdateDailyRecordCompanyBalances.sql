-- TeleCity Database Migration: Update DailyRecordCompanyBalances Table
-- Add IncomeCents and ExpenseCents columns to support company types
-- SQLite Database

-- Add new columns for Income and Expense
ALTER TABLE DailyRecordCompanyBalances ADD COLUMN IncomeCents INTEGER NOT NULL DEFAULT 0;
ALTER TABLE DailyRecordCompanyBalances ADD COLUMN ExpenseCents INTEGER NOT NULL DEFAULT 0;

-- Migrate existing data: AmountCents becomes income for positive values, expense for negative values
UPDATE DailyRecordCompanyBalances 
SET IncomeCents = CASE WHEN AmountCents > 0 THEN AmountCents ELSE 0 END,
    ExpenseCents = CASE WHEN AmountCents < 0 THEN ABS(AmountCents) ELSE 0 END;

-- Verify the columns were added
PRAGMA table_info(DailyRecordCompanyBalances);
