# TeleCity Dashboard – Desktop Application

A production-ready Windows desktop application for TeleCity business management, built with .NET 8 WPF. Replaces the existing Excel workflow while keeping Excel as a read-only export format.

---

## Technology Stack

| Layer | Technology |
|---|---|
| UI | WPF (.NET 8), MVVM (CommunityToolkit.Mvvm) |
| Database | SQLite via Entity Framework Core 8 |
| Sync | OneDrive shared folder (all PCs point to same `.db` file) |
| Locking | Application-level file lock with heartbeat |
| Export | ClosedXML (Excel), QuestPDF (PDF) |
| Import | ClosedXML (Excel) |
| Logging | Serilog (rolling daily file) |
| Password | PBKDF2-SHA256 (600k iterations, random salt) |
| Installer | WiX Toolset v4 |

---

## Prerequisites

- Windows 10/11 (x64)
- [.NET 8 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/8.0) — installed automatically by the MSI
- OneDrive for Business or Personal, synced and running on all PCs

---

## Building

```bash
# 1. Restore packages
dotnet restore TeleCityDashboard.sln

# 2. Build all projects
dotnet build TeleCityDashboard.sln -c Release

# 3. Run unit tests
dotnet test tests/TeleCity.Tests/TeleCity.Tests.csproj -v normal

# 4. Publish self-contained single-exe for Windows x64
dotnet publish src/TeleCity.WPF/TeleCity.WPF.csproj \
    -c Release \
    -r win-x64 \
    --self-contained true \
    -p:PublishSingleFile=true \
    -o ./publish/
```

---

## Building the Installer (WiX v4)

```bash
# Requires WiX Toolset v4:
dotnet tool install --global wix

# Build MSI from the installer directory
cd installer
wix build Product.wxs \
    -d "TeleCity.WPF.TargetDir=../publish/" \
    -o TeleCityDashboardSetup.msi
```

---

## Project Structure

```
TeleCityDashboard/
├── src/
│   ├── TeleCity.Domain/           # Entities, Enums (no dependencies)
│   ├── TeleCity.Application/      # Interfaces, DTOs
│   ├── TeleCity.Infrastructure/   # EF Core, Services, Export, Backup, Lock
│   └── TeleCity.WPF/              # WPF MVVM application, Views, ViewModels
├── tests/
│   └── TeleCity.Tests/            # xUnit tests (domain logic + infrastructure)
├── installer/
│   ├── TeleCitySetup.wixproj
│   └── Product.wxs
└── docs/
    ├── UserGuide.md
    └── DefinitionOfDone.md
```

---

## Configuration (`appsettings.json`)

Located in the installation directory alongside the `.exe`:

```json
{
  "TeleCity": {
    "OneDriveFolderPath": "C:\\Users\\Name\\OneDrive\\TeleCity",
    "BackupRetentionDays": 30,
    "LockTimeoutSeconds": 15,
    "StaleLockTimeoutSeconds": 30,
    "ShowAllDaysInMonth": false
  },
  "Serilog": {
    "MinimumLevel": { "Default": "Information" }
  }
}
```

> **Note:** `OneDriveFolderPath` is set by the First-Run wizard and saved automatically.

---

## File Locations

| File | Path |
|---|---|
| Database | `[OneDriveFolderPath]\telecity.db` |
| Backups | `[OneDriveFolderPath]\Backups\YYYY-MM-DD_HH-mm-ss\` |
| Excel Exports | `[OneDriveFolderPath]\Exports\YYYY\MM\TeleCity_YYYY-MM.xlsx` |
| PDF Exports | `[OneDriveFolderPath]\Exports\YYYY\MM\TeleCity_YYYY-MM.pdf` |
| Application Logs | `%AppData%\TeleCityDashboard\logs\telecity-YYYY-MM-DD.log` |
| Write Lock | `[OneDriveFolderPath]\telecity_write.lock` |

---

## Database Migrations

EF Core migrations are applied automatically on every startup. To add a new migration (development only):

```bash
cd src/TeleCity.Infrastructure
dotnet ef migrations add <MigrationName> \
    --startup-project ../TeleCity.WPF/ \
    --output-dir Data/Migrations
```

---

## Running on Multiple PCs

1. Install the application on each PC.
2. On first run, each PC runs the First-Run Wizard.
3. **All PCs must select the exact same OneDrive folder**.
4. Only the first PC to run creates the database; subsequent PCs connect to the existing one.
5. If the shared DB already has users, the First-Run wizard skips owner account creation.

---

## SQLite Configuration

The following PRAGMAs are applied at startup:

- `journal_mode=WAL` — concurrent reads during writes
- `busy_timeout=5000` — wait up to 5 s before returning SQLITE_BUSY
- `synchronous=NORMAL` — balanced safety/performance
- `foreign_keys=ON` — referential integrity enforced
- `cache_size=-8000` — 8 MB page cache

---

## Logging

Application logs are written to:
```
%AppData%\TeleCityDashboard\logs\telecity-YYYY-MM-DD.log
```
Retained for 30 days. Log level configurable in `appsettings.json`.
