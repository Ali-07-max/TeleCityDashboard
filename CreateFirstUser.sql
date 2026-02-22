-- Create first owner user for TeleCity
-- Run this against your telecity.db database

-- IMPORTANT: This script assumes the Users table already exists
-- If you need to create tables first, run DatabaseTables.sql first

-- Replace 'your_password_here' with your desired password
-- Note: The application uses password hashing, so you should let the app create the user
-- or use a pre-hashed password

-- Option A: Delete existing database and let app recreate (RECOMMENDED)
-- Simply delete telecity.db and restart the application

-- Option B: If you really need to insert a user directly, 
-- the app uses PBKDF2 hashing with SHA256. Here's what you need to do:

-- 1. First, run the app and when the login appears, close it
-- 2. Or use this placeholder (but you won't be able to login with it):
-- INSERT INTO Users (Username, PasswordHash, Role, IsActive, CreatedAt)
-- VALUES ('owner', 'PLACEHOLDER_HASH', 1, 1, datetime('now'));

-- The proper way is to let the application create the user through the wizard.
-- To do this, either:
-- 1. Delete telecity.db from your data folder and restart the app, OR
-- 2. Clear the OneDriveFolderPath in appsettings.json to trigger the wizard

-- To clear the path in appsettings.json, change it to:
/*
{
  "TeleCity": {
    "OneDriveFolderPath": "",
    ...
  }
}
*/
