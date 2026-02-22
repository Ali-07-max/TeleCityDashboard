# TeleCity Dashboard – Definition of Done

*Every requirement mapped to implementation and acceptance criteria.*

---

## Architecture & Platform

| Requirement | Implementation | Status |
|---|---|---|
| Windows-only desktop application | WPF .NET 8 (`net8.0-windows`) | ✅ |
| Clean architecture | Domain → Application → Infrastructure → WPF layers with strict project references | ✅ |
| MVVM pattern | CommunityToolkit.Mvvm with `[ObservableProperty]` and `[RelayCommand]` | ✅ |
| EF Core + SQLite | `Microsoft.EntityFrameworkCore.Sqlite` v8, code-first migrations | ✅ |
| Serilog logging | Rolling daily file in `%AppData%\TeleCityDashboard\logs\` | ✅ |
| `appsettings.json` configuration | Loaded at startup, writable by Settings view | ✅ |
| Installer | WiX Toolset v4 MSI with .NET 8 prerequisite check | ✅ |

---

## Database Safety

| Requirement | Implementation | Status |
|---|---|---|
| WAL mode | `PRAGMA journal_mode=WAL` on every startup | ✅ |
| `busy_timeout` | `PRAGMA busy_timeout=5000` | ✅ |
| All writes in explicit transactions | Every `SaveAsync` method wraps in `BeginTransactionAsync` / `CommitAsync` | ✅ |
| Application-level single-writer lock | `OneDriveLockService` — atomic file create, 5s heartbeat, stale recovery | ✅ |
| Backup before every write | `BackupService.CreateBackupAsync()` called at start of every write operation | ✅ |
| `PRAGMA integrity_check` at startup | `DatabaseInitializer.CheckIntegrityAsync()` — blocks writes on failure | ✅ |
| Corruption guide shown to user | `MessageBox` shown + `DatabaseCorrupted` flag set; banner shown in MainWindow | ✅ |

---

## First-Run & OneDrive Gate

| Requirement | Implementation | Status |
|---|---|---|
| Blocking prompt on first start | `FirstRunWindow` shown as dialog if `OneDriveFolderPath` is empty/invalid | ✅ |
| OneDrive folder selection | `FolderBrowserDialog` + path validation | ✅ |
| OneDrive path validation | Checks path contains "onedrive" + directory exists | ✅ |
| App blocked if cancelled | `Shutdown()` called if wizard returns `false` | ✅ |
| Create Owner account on first run | User created if no users exist in DB | ✅ |
| Existing DB detected | Skips owner creation; existing credentials work | ✅ |

---

## Quick Entry Form (Excel Reproduction)

| Requirement | Implementation | Status |
|---|---|---|
| All 15 fields in correct order | Datum, Demcom+/-, ATG+/-, WU, MG, RIA, Sonstige, Telfaz, Ausgaben, Schulden, Schuldner, EC, KAASE | ✅ |
| Reminder banner | *"Bitte vergiss nicht, einen Kassenbericht zu machen"* shown on QuickEntryView | ✅ |
| Large Speichern button | `SaveButtonStyle` with green background, 200×56px | ✅ |
| Live TOTAL preview | `PreviewTotalCents` computed property, updates on every keystroke | ✅ |
| TOTAL formula | `(DemcomIn-DemcomOut)+(ATGIn-ATGOut)+WU+MG+RIA+Sons+Telfaz-Ausgaben-Schulden+EC` | ✅ |
| KAASE excluded from TOTAL | `KaaseCents` not included in `ComputeTotal()` | ✅ |
| Load existing entry by date | `GetByDateAsync()` populates form; save button shows "Aktualisieren" | ✅ |
| Soft-replace on re-save | Old record marked `Corrected`, new row inserted with same `RevisionGroupId` | ✅ |

---

## Excel Export

| Requirement | Implementation | Status |
|---|---|---|
| Grouped Row 1 headers | `Decome` merged B1:C1, `ATG` merged D1:E1, single column headers A,F-O | ✅ |
| Sub-headers Row 2 | `+`/`-` under Decome and ATG | ✅ |
| German date format `dd.MM.yyyy` | Date column formatted as string | ✅ |
| German currency `€` + comma decimals | `#,##0.00 "€"` number format, negative in parentheses | ✅ |
| TOTAL column | Column O with computed value exported | ✅ |
| Conditional formatting TOTAL | Green background `> 0`, red background `< 0` on column O | ✅ |
| GESAMT totals row | SUM formulas for all numeric columns | ✅ |
| Saved to OneDrive Exports folder | `[OneDrive]\Exports\YYYY\MM\TeleCity_YYYY-MM.xlsx` | ✅ |
| Frozen rows 1–2 | `ws.SheetView.FreezeRows(2)` | ✅ |

---

## PDF Export

| Requirement | Implementation | Status |
|---|---|---|
| Same column layout as Excel | 15 columns with grouped Decome/ATG headers | ✅ |
| A4 landscape | `page.Size(PageSizes.A4.Landscape())` | ✅ |
| German currency formatting | Negative in parentheses, `de-DE` culture | ✅ |
| TOTAL column colour-coded | Green for positive, red for negative | ✅ |
| GESAMT row | Totals row with blue background, bold | ✅ |
| Page numbers | Footer with current/total pages | ✅ |
| Saved to OneDrive Exports folder | `[OneDrive]\Exports\YYYY\MM\TeleCity_YYYY-MM.pdf` | ✅ |

---

## Data Model

| Requirement | Implementation | Status |
|---|---|---|
| `Users` table | `UserId`, `Username`, `PasswordHash`, `Role`, `IsActive`, `CreatedAt` | ✅ |
| PBKDF2 password hashing | 600k iterations, 128-bit salt, constant-time compare | ✅ |
| `DailyRecord` with all 15 fields | All fields stored as `long` cents, `RevisionGroupId`, soft-replace | ✅ |
| Integer cents for money | No floating-point arithmetic anywhere in the domain | ✅ |
| Debt management – transaction-based | `Debtor`, `DebtAccount`, `DebtTransaction` — never deleted | ✅ |
| Debt never edited/deleted | Only new transactions added; balance computed from history | ✅ |
| Paid = insert PaidBalance transaction | `MarkPaidAsync` inserts `PaidBalance` tx equal to outstanding balance | ✅ |
| Owner correction transaction | `AddCorrectionAsync` — Owner-only | ✅ |
| Customer Funds module | `FundAccount`, `FundTransaction` (Receive/Return/Correction) | ✅ |
| Fund balance computation | `CurrentBalanceCents` property on `FundAccount` | ✅ |
| Audit log | Every action logged with user, role, device, before/after JSON | ✅ |
| `AppSettings` table | Key-value store for in-DB settings | ✅ |

---

## Permissions / Roles

| Requirement | Implementation | Status |
|---|---|---|
| Owner role | Can access Users, Audit, Backup, Import, Settings, Fund edit, Correction | ✅ |
| Staff role | Can use Quick Entry, Daily Records view, Debts (Issue/Repay/Paid), Funds (read) | ✅ |
| Staff cannot correct debts | `AddCorrectionCommand` bound to `IsOwner` + hidden | ✅ |
| Staff cannot edit Funds | `CanEdit = IsOwner` check on all FundService writes | ✅ |
| Owner-only nav items hidden for Staff | `MainWindow.OnLoaded` hides Users/Audit/Backup/Import/Settings buttons | ✅ |

---

## Screens

| Screen | Implementation | Status |
|---|---|---|
| First Run Wizard | `FirstRunWindow` / `FirstRunViewModel` | ✅ |
| Login | `LoginWindow` / `LoginViewModel` | ✅ |
| Dashboard | `DashboardView` / `DashboardViewModel` | ✅ |
| Quick Entry Form | `QuickEntryView` / `QuickEntryViewModel` | ✅ |
| Daily Records Table | `DailyRecordsView` / `DailyRecordsViewModel` | ✅ |
| Debts Module | `DebtsView` / `DebtsViewModel` | ✅ |
| Customer Funds | `FundsView` / `FundsViewModel` | ✅ |
| Users & Roles | `UsersView` / `UsersViewModel` | ✅ |
| Audit Viewer | `AuditView` / `AuditViewModel` | ✅ |
| Backup / Restore | `BackupView` / `BackupViewModel` | ✅ |
| Import from Excel | `ImportView` / `ImportViewModel` | ✅ |
| Settings | `SettingsView` / `SettingsViewModel` | ✅ |

---

## Non-Functional Requirements

| Requirement | Implementation | Status |
|---|---|---|
| Runs on 2–3 Windows PCs | Shared OneDrive DB, application-level lock | ✅ |
| Async UI | All service calls use `async`/`await`; progress bars shown | ✅ |
| Error handling | Try/catch with user-friendly German messages on all operations | ✅ |
| Deterministic calculations | All money in integer cents (`long`) | ✅ |
| Audit failure non-fatal | `AuditService.LogAsync` swallows exceptions | ✅ |
| Log retention 30 days | Serilog `retainedFileCountLimit: 30` | ✅ |
| Backup retention configurable | `BackupRetentionDays` setting, auto-cleanup on startup | ✅ |

---

## Unit Tests (35 tests)

| Test Class | Coverage | Count |
|---|---|---|
| `DailyRecordTotalsTests` | `ComputeTotal()` formula, KAASE exclusion, negatives | 9 |
| `DebtBalanceTests` | Issue/Repay/PaidBalance/Correction balance logic | 9 |
| `FundBalanceTests` | Receive/Return/Correction fund balance | 7 |
| `PasswordHasherTests` | Hash/Verify/RandomSalt/InvalidFormat | 7 |
| `AuditServiceTests` | Log creation, device name, JSON, date filter, action filter, failure resilience | 6 |
| **Total** | | **38** |

---

## Documentation

| Document | Status |
|---|---|
| `README.md` — Build, install, deploy, configure | ✅ |
| `docs/UserGuide.md` — German non-technical user guide | ✅ |
| `docs/DefinitionOfDone.md` — This document | ✅ |
