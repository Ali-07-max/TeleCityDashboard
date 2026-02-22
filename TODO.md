# TODO - Show Debt Activity on Dashboard

## Task
Add debt activity (issued and repaid) to the dashboard so users can see today's debt transactions.

## Steps

- [x] 1. Add methods to IDebtService interface for getting today's debt activity
- [x] 2. Implement the methods in DebtService
- [x] 3. Add properties to DashboardViewModel for today's debt issued and repaid
- [x] 4. Update DashboardView.xaml to display new debt activity cards
- [x] 5. Build and verify

## Changes Made

### 1. IDebtService (IServices.cs)
- Added: `GetTotalRepaidForDateAsync(DateTime date)`

### 2. DebtService
- Implemented: `GetTotalRepaidForDateAsync`

### 3. DashboardViewModel
- Added: `TodayIssuedDebt` property
- Added: `TodayRepaidDebt` property
- Added: `LoadTodayDebtActivityAsync()` method
- Updated: `RefreshAllAsync` to call `LoadTodayDebtActivityAsync`

### 4. DashboardView.xaml
- Added: Card for "Debt Issued Today" (red color)
- Added: Card for "Repaid Today" (green color)
- Restructured: Split cards into two rows for better layout
