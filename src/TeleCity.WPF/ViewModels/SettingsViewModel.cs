using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json.Linq;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Enums;
using TeleCity.WPF.Services;

namespace TeleCity.WPF.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IAuditService  _audit;
    private readonly SessionContext _session;

    [ObservableProperty] private string _oneDrivePath        = string.Empty;
    [ObservableProperty] private int    _backupRetentionDays = 30;
    [ObservableProperty] private int    _lockTimeoutSeconds  = 15;
    [ObservableProperty] private bool   _showAllDaysInMonth;
    [ObservableProperty] private string _selectedLanguage    = "de";
    [ObservableProperty] private string _statusMessage       = string.Empty;

    public List<string> AvailableLanguages { get; } = new() { "de", "en" };

    public LocalizationService Loc => LocalizationService.Instance;

    public SettingsViewModel(IConfiguration config, IAuditService audit, SessionContext session)
    {
        _audit   = audit;
        _session = session;

        var tc = config.GetSection("TeleCity");
        OneDrivePath        = tc["OneDriveFolderPath"] ?? string.Empty;
        if (int.TryParse(tc["BackupRetentionDays"], out var r) && r > 0) BackupRetentionDays = r;
        if (int.TryParse(tc["LockTimeoutSeconds"],  out var l) && l > 0) LockTimeoutSeconds  = l;
        if (bool.TryParse(tc["ShowAllDaysInMonth"], out var s)) ShowAllDaysInMonth = s;
        SelectedLanguage   = tc["Language"] ?? "de";
        
        // Apply language on load
        Loc.SetLanguage(SelectedLanguage);
    }

    [RelayCommand]
    private void Browse()
    {
        try
        {
            // Use a simple fallback approach for folder selection
            var dialog = new Microsoft.Win32.OpenFolderDialog
            {
                Title = Loc.CurrentLanguage == "en" ? "Select OneDrive folder for TeleCity database" : "OneDrive-Ordner für TeleCity-Datenbank auswählen",
                InitialDirectory = string.IsNullOrEmpty(OneDrivePath) ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) : OneDrivePath
            };
            
            if (dialog.ShowDialog() == true)
            {
                OneDrivePath = dialog.FolderName;
            }
        }
        catch (Exception ex)
        {
            var errorLabel = Loc.CurrentLanguage == "en" ? "Error" : "Fehler";
            StatusMessage = $"❌ {errorLabel}: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(OneDrivePath) && !Directory.Exists(OneDrivePath))
            {
                StatusMessage = Loc.CurrentLanguage == "en" ? "❌ Folder does not exist." : "❌ Ordner existiert nicht.";
                return;
            }

            var settingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
            var json = File.ReadAllText(settingsPath);
            var obj  = JObject.Parse(json);

            var tc = (JObject)(obj["TeleCity"] ??= new JObject());
            tc["OneDriveFolderPath"]  = OneDrivePath;
            tc["BackupRetentionDays"] = BackupRetentionDays;
            tc["LockTimeoutSeconds"]  = LockTimeoutSeconds;
            tc["ShowAllDaysInMonth"]  = ShowAllDaysInMonth;
            tc["Language"]            = SelectedLanguage;

            File.WriteAllText(settingsPath, obj.ToString(Newtonsoft.Json.Formatting.Indented));

            // Apply language change immediately
            Loc.SetLanguage(SelectedLanguage);

            await _audit.LogAsync(_session.CurrentUserId, _session.CurrentRole,
                AuditActionType.SettingsChanged, "Settings");

            StatusMessage = Loc.CurrentLanguage == "en" 
                ? "✅ Settings saved. Please restart the application." 
                : "✅ Einstellungen gespeichert. Bitte die Anwendung neu starten.";
        }
        catch (Exception ex) 
        { 
            var errorLabel = Loc.CurrentLanguage == "en" ? "Error" : "Fehler";
            StatusMessage = $"❌ {errorLabel}: {ex.Message}"; 
        }
    }
}
