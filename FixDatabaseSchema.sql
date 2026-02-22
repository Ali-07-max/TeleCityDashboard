-- ============================================================
-- TeleCity Database Schema Fix Script
-- ============================================================
-- This script adds missing columns to the DailyRecords table
-- Run this if you have an older database that was created before v1.0.0
-- ============================================================

-- Enable foreign keys
PRAGMA foreign_keys = ON;

-- ============================================================
-- Add DifferenceCents column if it doesn't exist
-- ============================================================
-- This column was added in v1.0.0 for the difference calculation feature

ALTER TABLE DailyRecords ADD COLUMN DifferenceCents INTEGER NOT NULL DEFAULT 0;

-- ============================================================
-- Verify the column was added
-- ============================================================
PRAGMA table_info(DailyRecords);

-- ============================================================
-- Done!
-- ============================================================
-- The database schema has been updated.
-- ============================================================
