# Category 1: File System Watcher Implementation

## TODO List

- [x] 1. Create DatabaseWatcherService - A service to monitor database file changes
- [x] 2. Modify SessionContext - Add LastRefresh timestamp and database folder path
- [x] 3. Update App.xaml.cs - Register DatabaseWatcherService as singleton
- [x] 4. Update MainWindow.xaml.cs - Initialize watcher on startup and handle notifications
- [x] 5. Add RecordLocalChange to FundsViewModel (other save methods)
- [x] 6. Add "Daten wurden aktualisiert" notification banner to MainWindow.xaml
- [x] 7. Update QuickEntryViewModel - Record local change after save
- [x] 8. Update DebtsViewModel - Record local change after save
- [x] 9. Update UsersViewModel - Record local change after user operations
- [x] 10. Test the implementation

## Implementation Complete

The File System Watcher (Category 1) has been implemented. Here's what was added:

### Files Created:
1. **DatabaseWatcherService.cs** - Monitors database file for changes using FileSystemWatcher

### Files Modified:
1. **SessionContext.cs** - Added LastRefresh and DatabaseFolder properties
2. **App.xaml.cs** - Registered DatabaseWatcherService as singleton
3. **MainWindow.xaml.cs** - Added watcher initialization and notification handling
4. **MainWindow.xaml** - Added notification banner
5. **QuickEntryViewModel.cs** - Added RecordLocalChange() call after save
6. **DebtsViewModel.cs** - Added RecordLocalChange() call after save
7. **FundsViewModel.cs** - Added RecordLocalChange() call after save
8. **UsersViewModel.cs** - Added RecordLocalChange() call after user operations

### How it Works:
1. When app starts, MainWindow initializes DatabaseWatcherService
2. FileSystemWatcher monitors telecity.db for LastWrite changes
3. When changes detected (from another PC), notification banner appears
4. User clicks banner to refresh current view
5. After local save, RecordLocalChange() prevents self-triggered refresh

### Features:
- **Auto-detection**: Detects when database file changes on OneDrive
- **Debouncing**: Ignores changes within 3 seconds of local save
- **Visual notification**: Shows banner when data changed on another PC
- **Manual refresh**: Click banner to reload current view
- **All save operations covered**: Quick Entry, Debts, Funds, Users
