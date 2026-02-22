using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace TeleCity.WPF.Services;

public class LocalizationService : INotifyPropertyChanged
{
    private static LocalizationService? _instance;
    public static LocalizationService Instance => _instance ??= new LocalizationService();

    private string _currentLanguage = "de"; // Default German

    public event PropertyChangedEventHandler? PropertyChanged;

    public string CurrentLanguage
    {
        get => _currentLanguage;
        set
        {
            if (_currentLanguage != value)
            {
                _currentLanguage = value;
                OnPropertyChanged();
                // Notify all string properties changed
                OnPropertyChanged(nameof(AppTitle));
                OnPropertyChanged(nameof(Dashboard));
                OnPropertyChanged(nameof(QuickEntry));
                OnPropertyChanged(nameof(DailyRecords));
                OnPropertyChanged(nameof(Debts));
                OnPropertyChanged(nameof(Funds));
                OnPropertyChanged(nameof(Users));
                OnPropertyChanged(nameof(Audit));
                OnPropertyChanged(nameof(Backup));
                OnPropertyChanged(nameof(Import));
                OnPropertyChanged(nameof(Settings));
                OnPropertyChanged(nameof(Logout));
                OnPropertyChanged(nameof(Login));
                OnPropertyChanged(nameof(Username));
                OnPropertyChanged(nameof(Password));
                OnPropertyChanged(nameof(LoginButton));
                OnPropertyChanged(nameof(OwnerUser));
                OnPropertyChanged(nameof(CreateOwnerUser));
                OnPropertyChanged(nameof(UsernameLabel));
                OnPropertyChanged(nameof(PasswordLabel));
                OnPropertyChanged(nameof(ConfirmPasswordLabel));
                OnPropertyChanged(nameof(FinishButton));
                OnPropertyChanged(nameof(CancelButton));
                OnPropertyChanged(nameof(OneDriveFolder));
                OnPropertyChanged(nameof(SelectFolder));
                OnPropertyChanged(nameof(BackupSettings));
                OnPropertyChanged(nameof(BackupRetentionDays));
                OnPropertyChanged(nameof(LockTimeout));
                OnPropertyChanged(nameof(DisplaySettings));
                OnPropertyChanged(nameof(ShowAllDays));
                OnPropertyChanged(nameof(Language));
                OnPropertyChanged(nameof(SaveSettings));
                OnPropertyChanged(nameof(Search));
                OnPropertyChanged(nameof(Add));
                OnPropertyChanged(nameof(Edit));
                OnPropertyChanged(nameof(Delete));
                OnPropertyChanged(nameof(Save));
                OnPropertyChanged(nameof(Cancel));
                OnPropertyChanged(nameof(Date));
                OnPropertyChanged(nameof(Name));
                OnPropertyChanged(nameof(Amount));
                OnPropertyChanged(nameof(Note));
                OnPropertyChanged(nameof(Description));
                OnPropertyChanged(nameof(Status));
                OnPropertyChanged(nameof(Export));
                OnPropertyChanged(nameof(Refresh));
                OnPropertyChanged(nameof(StartDate));
                OnPropertyChanged(nameof(EndDate));
                OnPropertyChanged(nameof(Total));
                OnPropertyChanged(nameof(Active));
                OnPropertyChanged(nameof(Inactive));
                OnPropertyChanged(nameof(Morning));
                OnPropertyChanged(nameof(Afternoon));
                OnPropertyChanged(nameof(Evening));
                OnPropertyChanged(nameof(All));
                OnPropertyChanged(nameof(Yes));
                OnPropertyChanged(nameof(No));
                OnPropertyChanged(nameof(Confirm));
                OnPropertyChanged(nameof(ConfirmDelete));
                OnPropertyChanged(nameof(UserManagement));
                OnPropertyChanged(nameof(CreateNewUser));
                OnPropertyChanged(nameof(Role));
                OnPropertyChanged(nameof(ChangePassword));
                OnPropertyChanged(nameof(AuditLog));
                OnPropertyChanged(nameof(ActionType));
                OnPropertyChanged(nameof(DeviceName));
                OnPropertyChanged(nameof(CreatedAt));
                OnPropertyChanged(nameof(RestoreBackup));
                OnPropertyChanged(nameof(CreateBackup));
                OnPropertyChanged(nameof(ImportData));
                OnPropertyChanged(nameof(DebtorInfo));
                OnPropertyChanged(nameof(DebtAccount));
                OnPropertyChanged(nameof(Transactions));
                OnPropertyChanged(nameof(FundAccount));
                OnPropertyChanged(nameof(AddTransaction));
                OnPropertyChanged(nameof(RemoveTransaction));
                OnPropertyChanged(nameof(SchuldnerInfo));
                OnPropertyChanged(nameof(DemcomPlus));
                OnPropertyChanged(nameof(DemcomMinus));
                OnPropertyChanged(nameof(BondisPlus));
                OnPropertyChanged(nameof(BondisMinus));
                OnPropertyChanged(nameof(OtherIncome));
                OnPropertyChanged(nameof(OtherExpenses));
                OnPropertyChanged(nameof(Remarks));
                OnPropertyChanged(nameof(WorkingHours));
                OnPropertyChanged(nameof(StartTime));
                OnPropertyChanged(nameof(EndTime));
                OnPropertyChanged(nameof(BreakTime));
                OnPropertyChanged(nameof(TotalHours));
                OnPropertyChanged(nameof(SaveEntry));
                OnPropertyChanged(nameof(ClearForm));
                OnPropertyChanged(nameof(Owner));
                OnPropertyChanged(nameof(Employee));
                OnPropertyChanged(nameof(Admin));
                OnPropertyChanged(nameof(OldPassword));
                OnPropertyChanged(nameof(NewPassword));
                OnPropertyChanged(nameof(NewUsername));
                OnPropertyChanged(nameof(SelectFile));
                OnPropertyChanged(nameof(ImportSuccess));
                OnPropertyChanged(nameof(ImportError));
                OnPropertyChanged(nameof(ExportSuccess));
                OnPropertyChanged(nameof(ExportError));
                OnPropertyChanged(nameof(BackupSuccess));
                OnPropertyChanged(nameof(BackupError));
                OnPropertyChanged(nameof(RestoreSuccess));
                OnPropertyChanged(nameof(RestoreError));
                OnPropertyChanged(nameof(EnterUsername));
                OnPropertyChanged(nameof(EnterPassword));
                OnPropertyChanged(nameof(PasswordsDoNotMatch));
                OnPropertyChanged(nameof(InvalidCredentials));
                OnPropertyChanged(nameof(UserCreated));
                OnPropertyChanged(nameof(UserUpdated));
                OnPropertyChanged(nameof(UserDeleted));
                OnPropertyChanged(nameof(PasswordChanged));
                OnPropertyChanged(nameof(SettingsSaved));
                OnPropertyChanged(nameof(NoDataToExport));
                OnPropertyChanged(nameof(SelectDateRange));
                OnPropertyChanged(nameof(NoBackupFound));
                OnPropertyChanged(nameof(BackupRestored));
                OnPropertyChanged(nameof(ConfirmRestore));
                OnPropertyChanged(nameof(OldBackupFiles));
                OnPropertyChanged(nameof(NewerThan30Days));
                OnPropertyChanged(nameof(OlderThan30Days));
                OnPropertyChanged(nameof(NoOldBackups));
                OnPropertyChanged(nameof(BackupFolder));
                OnPropertyChanged(nameof(DatabaseFile));
                OnPropertyChanged(nameof(FolderPath));
                OnPropertyChanged(nameof(RestartRequired));
                OnPropertyChanged(nameof(OlderBackupsDeleted));
                OnPropertyChanged(nameof(DeleteOldBackups));
            }
        }
    }

    // Navigation
    public string AppTitle => _currentLanguage == "en" ? "TeleCity Dashboard" : "TeleCity Dashboard";
    public string Dashboard => _currentLanguage == "en" ? "Dashboard" : "Dashboard";
    public string QuickEntry => _currentLanguage == "en" ? "Quick Entry" : "Schnelleingabe";
    public string DailyRecords => _currentLanguage == "en" ? "Daily Records" : "Tagesberichte";
    public string Debts => _currentLanguage == "en" ? "Debts" : "Schulden";
    public string Funds => _currentLanguage == "en" ? "Customer Funds" : "Kundenfonds";
    public string Users => _currentLanguage == "en" ? "Users" : "Benutzer";
    public string Audit => _currentLanguage == "en" ? "Audit Log" : "Protokoll";
    public string Backup => _currentLanguage == "en" ? "Backup" : "Sicherung";
    public string Import => _currentLanguage == "en" ? "Import" : "Importieren";
    public string Settings => _currentLanguage == "en" ? "Settings" : "Einstellungen";
    public string Logout => _currentLanguage == "en" ? "Logout" : "Abmelden";
    public string Login => _currentLanguage == "en" ? "Login" : "Anmelden";

    // Login
    public string Username => _currentLanguage == "en" ? "Username" : "Benutzername";
    public string Password => _currentLanguage == "en" ? "Password" : "Passwort";
    public string LoginButton => _currentLanguage == "en" ? "Login" : "Anmelden";
    public string OwnerUser => _currentLanguage == "en" ? "Owner User" : "Benutzer anlegen";
    public string CreateOwnerUser => _currentLanguage == "en" ? "Create Owner User" : "Benutzer anlegen";
    public string UsernameLabel => _currentLanguage == "en" ? "Username *" : "Benutzername *";
    public string PasswordLabel => _currentLanguage == "en" ? "Password *" : "Passwort *";
    public string ConfirmPasswordLabel => _currentLanguage == "en" ? "Confirm Password *" : "Passwort bestätigen *";
    public string FinishButton => _currentLanguage == "en" ? "Finish" : "Fertig";
    public string CancelButton => _currentLanguage == "en" ? "Cancel" : "Abbrechen";

    // Settings
    public string OneDriveFolder => _currentLanguage == "en" ? "OneDrive Database Folder" : "OneDrive-Datenbankordner";
    public string SelectFolder => _currentLanguage == "en" ? "Browse" : "Durchsuchen";
    public string BackupSettings => _currentLanguage == "en" ? "Backup Settings" : "Sicherungseinstellungen";
    public string BackupRetentionDays => _currentLanguage == "en" ? "Backup Retention (Days)" : "Backup-Aufbewahrung (Tage)";
    public string LockTimeout => _currentLanguage == "en" ? "Lock Timeout (Seconds)" : "Schreibsperre Timeout (Sekunden)";
    public string DisplaySettings => _currentLanguage == "en" ? "Display Settings" : "Anzeigeeinstellungen";
    public string ShowAllDays => _currentLanguage == "en" ? "Show all days of month (even without entries)" : "Alle Tage des Monats anzeigen (auch ohne Einträge)";
    public string Language => _currentLanguage == "en" ? "Language" : "Sprache";
    public string SaveSettings => _currentLanguage == "en" ? "Save Settings" : "Einstellungen speichern";

    // Common
    public string Search => _currentLanguage == "en" ? "Search" : "Suchen";
    public string Add => _currentLanguage == "en" ? "Add" : "Hinzufügen";
    public string Edit => _currentLanguage == "en" ? "Edit" : "Bearbeiten";
    public string Delete => _currentLanguage == "en" ? "Delete" : "Löschen";
    public string Save => _currentLanguage == "en" ? "Save" : "Speichern";
    public string Cancel => _currentLanguage == "en" ? "Cancel" : "Abbrechen";
    public string Date => _currentLanguage == "en" ? "Date" : "Datum";
    public string Name => _currentLanguage == "en" ? "Name" : "Name";
    public string Amount => _currentLanguage == "en" ? "Amount" : "Betrag";
    public string Note => _currentLanguage == "en" ? "Note" : "Notiz";
    public string Description => _currentLanguage == "en" ? "Description" : "Beschreibung";
    public string Status => _currentLanguage == "en" ? "Status" : "Status";
    public string Export => _currentLanguage == "en" ? "Export" : "Exportieren";
    public string Refresh => _currentLanguage == "en" ? "Refresh" : "Aktualisieren";
    public string StartDate => _currentLanguage == "en" ? "Start Date" : "Startdatum";
    public string EndDate => _currentLanguage == "en" ? "End Date" : "Enddatum";
    public string Total => _currentLanguage == "en" ? "Total" : "Gesamt";
    public string Active => _currentLanguage == "en" ? "Active" : "Aktiv";
    public string Inactive => _currentLanguage == "en" ? "Inactive" : "Inaktiv";
    public string Morning => _currentLanguage == "en" ? "Morning" : "Vormittag";
    public string Afternoon => _currentLanguage == "en" ? "Afternoon" : "Nachmittag";
    public string Evening => _currentLanguage == "en" ? "Evening" : "Abend";
    public string All => _currentLanguage == "en" ? "All" : "Alle";
    public string Yes => _currentLanguage == "en" ? "Yes" : "Ja";
    public string No => _currentLanguage == "en" ? "No" : "Nein";
    public string Confirm => _currentLanguage == "en" ? "Confirm" : "Bestätigen";
    public string ConfirmDelete => _currentLanguage == "en" ? "Are you sure you want to delete?" : "Möchten Sie wirklich löschen?";

    // Users
    public string UserManagement => _currentLanguage == "en" ? "User Management" : "Benutzerverwaltung";
    public string CreateNewUser => _currentLanguage == "en" ? "Create New User" : "Neuen Benutzer anlegen";
    public string Role => _currentLanguage == "en" ? "Role" : "Rolle";
    public string ChangePassword => _currentLanguage == "en" ? "Change Password" : "PW ändern";

    // Audit
    public string AuditLog => _currentLanguage == "en" ? "Audit Log" : "Protokoll";
    public string ActionType => _currentLanguage == "en" ? "Action Type" : "Aktionstyp";
    public string DeviceName => _currentLanguage == "en" ? "Device Name" : "Gerätename";
    public string CreatedAt => _currentLanguage == "en" ? "Created At" : "Erstellt am";

    // Backup
    public string RestoreBackup => _currentLanguage == "en" ? "Restore Backup" : "Sicherung wiederherstellen";
    public string CreateBackup => _currentLanguage == "en" ? "Create Backup" : "Sicherung erstellen";

    // Import
    public string ImportData => _currentLanguage == "en" ? "Import Data" : "Daten importieren";

    // Debts
    public string DebtorInfo => _currentLanguage == "en" ? "Debtor Info" : "Schuldner-Info";
    public string DebtAccount => _currentLanguage == "en" ? "Debt Account" : "Schuldenkonto";
    public string Transactions => _currentLanguage == "en" ? "Transactions" : "Transaktionen";
    public string AddTransaction => _currentLanguage == "en" ? "Add Transaction" : "Transaktion hinzufügen";
    public string RemoveTransaction => _currentLanguage == "en" ? "Remove Transaction" : "Transaktion entfernen";

    // Funds
    public string FundAccount => _currentLanguage == "en" ? "Fund Account" : "Fondskonto";

    // Quick Entry / Daily Records
    public string SchuldnerInfo => _currentLanguage == "en" ? "Debtor Info" : "SchuldnerInfo";
    public string DemcomPlus => _currentLanguage == "en" ? "Demcom +" : "Demcom +";
    public string DemcomMinus => _currentLanguage == "en" ? "Demcom -" : "Demcom -";
    public string BondisPlus => _currentLanguage == "en" ? "Bondis +" : "Bondis +";
    public string BondisMinus => _currentLanguage == "en" ? "Bondis -" : "Bondis -";
    public string OtherIncome => _currentLanguage == "en" ? "Other Income" : "Sonstiges Einkommen";
    public string OtherExpenses => _currentLanguage == "en" ? "Other Expenses" : "Sonstige Ausgaben";
    public string Remarks => _currentLanguage == "en" ? "Remarks" : "Bemerkungen";
    public string WorkingHours => _currentLanguage == "en" ? "Working Hours" : "Arbeitszeit";
    public string StartTime => _currentLanguage == "en" ? "Start Time" : "Startzeit";
    public string EndTime => _currentLanguage == "en" ? "End Time" : "Endzeit";
    public string BreakTime => _currentLanguage == "en" ? "Break Time" : "Pause";
    public string TotalHours => _currentLanguage == "en" ? "Total Hours" : "Stunden gesamt";
    public string SaveEntry => _currentLanguage == "en" ? "Save Entry" : "Eintrag speichern";
    public string ClearForm => _currentLanguage == "en" ? "Clear Form" : "Formular leeren";

    // Roles
    public string Owner => _currentLanguage == "en" ? "Owner" : "Inhaber";
    public string Employee => _currentLanguage == "en" ? "Employee" : "Mitarbeiter";
    public string Admin => _currentLanguage == "en" ? "Admin" : "Administrator";

    // Password Change
    public string OldPassword => _currentLanguage == "en" ? "Old Password" : "Altes Passwort";
    public string NewPassword => _currentLanguage == "en" ? "New Password" : "Neues Passwort";

    // New Username
    public string NewUsername => _currentLanguage == "en" ? "New Username" : "Neuer Benutzername";

    // Import/Export Messages
    public string SelectFile => _currentLanguage == "en" ? "Select File" : "Datei auswählen";
    public string ImportSuccess => _currentLanguage == "en" ? "Import successful" : "Import erfolgreich";
    public string ImportError => _currentLanguage == "en" ? "Import error" : "Import fehlgeschlagen";
    public string ExportSuccess => _currentLanguage == "en" ? "Export successful" : "Export erfolgreich";
    public string ExportError => _currentLanguage == "en" ? "Export error" : "Export fehlgeschlagen";
    public string BackupSuccess => _currentLanguage == "en" ? "Backup created successfully" : "Sicherung erfolgreich erstellt";
    public string BackupError => _currentLanguage == "en" ? "Backup error" : "Fehler bei Sicherung";
    public string RestoreSuccess => _currentLanguage == "en" ? "Backup restored successfully" : "Sicherung erfolgreich wiederhergestellt";
    public string RestoreError => _currentLanguage == "en" ? "Restore error" : "Fehler bei Wiederherstellung";

    // Validation Messages
    public string EnterUsername => _currentLanguage == "en" ? "Please enter username" : "Bitte Benutzername eingeben";
    public string EnterPassword => _currentLanguage == "en" ? "Please enter password" : "Bitte Passwort eingeben";
    public string PasswordsDoNotMatch => _currentLanguage == "en" ? "Passwords do not match" : "Passwörter stimmen nicht überein";
    public string InvalidCredentials => _currentLanguage == "en" ? "Invalid credentials" : "Ungültige Anmeldedaten";
    public string UserCreated => _currentLanguage == "en" ? "User created successfully" : "Benutzer erfolgreich erstellt";
    public string UserUpdated => _currentLanguage == "en" ? "User updated successfully" : "Benutzer erfolgreich aktualisiert";
    public string UserDeleted => _currentLanguage == "en" ? "User deleted successfully" : "Benutzer erfolgreich gelöscht";
    public string PasswordChanged => _currentLanguage == "en" ? "Password changed successfully" : "Passwort erfolgreich geändert";
    public string SettingsSaved => _currentLanguage == "en" ? "Settings saved" : "Einstellungen gespeichert";
    public string NoDataToExport => _currentLanguage == "en" ? "No data to export" : "Keine Daten zum Exportieren";
    public string SelectDateRange => _currentLanguage == "en" ? "Please select date range" : "Bitte Zeitraum auswählen";
    public string NoBackupFound => _currentLanguage == "en" ? "No backup found" : "Keine Sicherung gefunden";
    public string BackupRestored => _currentLanguage == "en" ? "Backup restored" : "Sicherung wiederhergestellt";
    public string ConfirmRestore => _currentLanguage == "en" ? "Are you sure you want to restore this backup?" : "Möchten Sie diese Sicherung wirklich wiederherstellen?";
    public string OldBackupFiles => _currentLanguage == "en" ? "Old Backup Files" : "Alte Sicherungsdateien";
    public string NewerThan30Days => _currentLanguage == "en" ? "Newer than 30 days" : "Weniger als 30 Tage alt";
    public string OlderThan30Days => _currentLanguage == "en" ? "Older than 30 days" : "Älter als 30 Tage";
    public string NoOldBackups => _currentLanguage == "en" ? "No old backups found" : "Keine alten Sicherungen gefunden";
    public string BackupFolder => _currentLanguage == "en" ? "Backup Folder" : "Sicherungsordner";
    public string DatabaseFile => _currentLanguage == "en" ? "Database File" : "Datenbankdatei";
    public string FolderPath => _currentLanguage == "en" ? "Folder Path" : "Ordnerpfad";
    public string RestartRequired => _currentLanguage == "en" ? "Please restart the application" : "Bitte die Anwendung neu starten";
    public string OlderBackupsDeleted => _currentLanguage == "en" ? "Old backups deleted" : "Alte Sicherungen gelöscht";
    public string DeleteOldBackups => _currentLanguage == "en" ? "Delete Old Backups" : "Alte Sicherungen löschen";

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public void SetLanguage(string language)
    {
        CurrentLanguage = language;
    }
}
