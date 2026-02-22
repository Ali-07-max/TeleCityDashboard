# TeleCity Dashboard - Changes Verification Guide

## Overview of Implemented Changes

### 1. Difference Calculation (CASH - TOTAL)

**What was implemented:**
- Added `DifferenceCents` field to `DailyRecord` entity
- Added `ComputeDifference()` method that calculates: Difference = KaaseCents (Cash) - TotalCents
- Updated QuickEntryView to show live preview of difference
- Updated DailyRecordsView to display difference column in the table
- Updated Monthly summary to show total difference

**How to verify:**
1. Open the application and navigate to Quick Entry
2. Enter values for different fields and set a value in "KAASE (Kassenbestand)"
3. Observe the "Differenz (Kasse - Total)" field showing the live calculation
4. Save the record
5. Go to Daily Records and verify the "Differenz" column shows the calculated value
6. Check the monthly summary at the bottom shows "Monatssumme Differenz"

### 2. Database Architecture Fix (Multi-PC Sync Issue)

**What was implemented:**
- Modified `DatabaseInitializer` to check if the database file exists BEFORE attempting to create it
- If the file doesn't exist, an error message is shown and NO new database is created
- This ensures all PCs use the same database file from OneDrive

**How to verify:**
1. Ensure you have a working `telecity.db` file in your OneDrive folder
2. Start the application - it should connect to the existing database
3. To test the error handling:
   - Temporarily rename/delete the telecity.db file
   - Start the application
   - You should see an error message: "Datenbankdatei nicht gefunden..."
   - The application should NOT create a new database automatically

### 3. Debt Management Improvements

**What was implemented:**
- The debt management system already had individual debtor management
- Added Total Debts display on the Dashboard showing:
  - Total amount owed across all debtors
  - Number of debtors
- Individual debtor management available in Debts section

**How to verify:**
1. Go to Dashboard - observe the "Total Debts" card showing total debts
2. Click "Debts" to access the debt management section
3. Create a new debtor with "➕ Neuen Schuldner anlegen"
4. Issue a debt with "📤 Schuld ausstellen"
5. Make a repayment with "📥 Rückzahlung"
6. View transaction history for each debtor
7. Each debtor's balance is tracked individually

## Database Migration

After deploying these changes, you need to run EF Core migrations to add the new column:

```
powershell
# Navigate to the project directory
cd src/TeleCity.Infrastructure

# Add a migration for the new column
dotnet ef migrations add AddDifferenceCents

# Apply the migration
dotnet ef database update
```

Or alternatively, the application will handle this automatically on first run if using `MigrateAsync()`.

## Testing Checklist

- [ ] Quick Entry: Difference shows correctly in preview
- [ ] Quick Entry: Record saves with difference calculated
- [ ] Daily Records: Difference column displays correctly
- [ ] Daily Records: Monthly difference sum is correct
- [ ] Database: Application refuses to start without existing database
- [ ] Database: Error message shown when database missing
- [ ] Debts: Dashboard shows total debts
- [ ] Debts: Can create individual debtors
- [ ] Debts: Can issue debt to a debtor
- [ ] Debts: Can record repayments
- [ ] Debts: Transaction history shows correctly

## Common Issues

1. **Build Errors**: If you see namespace errors, ensure all projects reference each other correctly in the solution.

2. **Database Locked**: If you see "Database locked" errors, ensure no other PC is currently writing to the database.

3. **Migration Errors**: If you have an existing database, you may need to add a migration and update the database.

## Support

For issues or questions, check the application logs in:
`%APPDATA%\TeleCityDashboard\logs\`
