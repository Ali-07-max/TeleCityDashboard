using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json.Linq;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;
using TeleCity.WPF.Services;

namespace TeleCity.WPF.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IAuditService   _audit;
    private readonly ICompanyService _companyService;
    private readonly SessionContext  _session;

    [ObservableProperty] private string _oneDrivePath          = string.Empty;
    [ObservableProperty] private int    _backupRetentionDays   = 30;
    [ObservableProperty] private int    _lockTimeoutSeconds    = 15;
    [ObservableProperty] private bool   _showAllDaysInMonth;
    [ObservableProperty] private string _selectedLanguage      = "de";
    [ObservableProperty] private string _statusMessage         = string.Empty;

    // Company management
    [ObservableProperty] private List<Company> _companies       = new();
    [ObservableProperty] private Company?      _selectedCompany;
    [ObservableProperty] private bool          _isEditingCompany;
    [ObservableProperty] private string       _editCompanyName        = string.Empty;
    [ObservableProperty] private string       _editCompanyDisplayName = string.Empty;
    [ObservableProperty] private CompanyType  _editCompanyType        = CompanyType.Other;
    [ObservableProperty] private bool         _editCompanyIsActive    = true;
    [ObservableProperty] private int          _editCompanyDisplayOrder = 10;

    public List<string> AvailableLanguages { get; } = new() { "de", "en" };
    public List<CompanyType> AvailableCompanyTypes { get; } = Enum.GetValues<CompanyType>().ToList();

    public LocalizationService Loc => LocalizationService.Instance;

    public SettingsViewModel(IConfiguration config, IAuditService audit, ICompanyService companyService, SessionContext session)
    {
        _audit          = audit;
        _companyService = companyService;
        _session        = session;

        var tc = config.GetSection("TeleCity");
        OneDrivePath        = tc["OneDriveFolderPath"] ?? string.Empty;
        if (int.TryParse(tc["BackupRetentionDays"], out var r) && r > 0) BackupRetentionDays = r;
        if (int.TryParse(tc["LockTimeoutSeconds"],  out var l) && l > 0) LockTimeoutSeconds  = l;
        if (bool.TryParse(tc["ShowAllDaysInMonth"], out var s)) ShowAllDaysInMonth = s;
        SelectedLanguage   = tc["Language"] ?? "de";
        
        // Apply language on load
        Loc.SetLanguage(SelectedLanguage);

        // Load companies
        _ = LoadCompaniesAsync();
    }

    private async Task LoadCompaniesAsync()
    {
        try
        {
            Companies = await _companyService.GetAllCompaniesAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Error loading companies: {ex.Message}";
        }
    }

    [RelayCommand]
    private void AddCompany()
    {
        EditCompanyName        = string.Empty;
        EditCompanyDisplayName = string.Empty;
        EditCompanyType        = CompanyType.Other;
        EditCompanyIsActive    = true;
        EditCompanyDisplayOrder = Companies.Count > 0 ? Companies.Max(c => c.DisplayOrder) + 1 : 1;
        SelectedCompany        = null;
        IsEditingCompany      = true;
    }

    [RelayCommand]
    private void EditCompany()
    {
        if (SelectedCompany == null) return;

        EditCompanyName        = SelectedCompany.Name;
        EditCompanyDisplayName = SelectedCompany.DisplayName;
        EditCompanyType        = SelectedCompany.Type;
        EditCompanyIsActive    = SelectedCompany.IsActive;
        EditCompanyDisplayOrder = SelectedCompany.DisplayOrder;
        IsEditingCompany      = true;
    }

    [RelayCommand]
    private async Task SaveCompanyAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(EditCompanyName) || string.IsNullOrWhiteSpace(EditCompanyDisplayName))
            {
                StatusMessage = Loc.CurrentLanguage == "en" 
                    ? "❌ Company name and display name are required." 
                    : "❌ Firmenname und Anzeigename sind erforderlich.";
                return;
            }

            if (SelectedCompany == null)
            {
                // Create new company
                await _companyService.CreateCompanyAsync(
                    EditCompanyName, 
                    EditCompanyDisplayName, 
                    EditCompanyType, 
                    EditCompanyDisplayOrder, 
                    _session.CurrentUserId);
                StatusMessage = Loc.CurrentLanguage == "en" 
                    ? "✅ Company created successfully." 
                    : "✅ Firma erfolgreich erstellt.";
            }
            else
            {
                // Update existing company
                await _companyService.UpdateCompanyAsync(
                    SelectedCompany.CompanyId,
                    EditCompanyName, 
                    EditCompanyDisplayName, 
                    EditCompanyType, 
                    EditCompanyIsActive, 
                    EditCompanyDisplayOrder, 
                    _session.CurrentUserId);
                StatusMessage = Loc.CurrentLanguage == "en" 
                    ? "✅ Company updated successfully." 
                    : "✅ Firma erfolgreich aktualisiert.";
            }

            IsEditingCompany = false;
            await LoadCompaniesAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Error saving company: {ex.Message}";
        }
    }

    [RelayCommand]
    private void CancelEditCompany()
    {
        IsEditingCompany = false;
    }

    [RelayCommand]
    private async Task DeleteCompanyAsync()
    {
        if (SelectedCompany == null) return;

        try
        {
            var result = System.Windows.MessageBox.Show(
                Loc.CurrentLanguage == "en"
                    ? $"Are you sure you want to delete '{SelectedCompany.DisplayName}'?"
                    : $"Möchten Sie '{SelectedCompany.DisplayName}' wirklich löschen?",
                Loc.CurrentLanguage == "en" ? "Confirm Delete" : "Löschen bestätigen",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Question);

            if (result == System.Windows.MessageBoxResult.Yes)
            {
                await _companyService.DeleteCompanyAsync(SelectedCompany.CompanyId, _session.CurrentUserId);
                StatusMessage = Loc.CurrentLanguage == "en" 
                    ? "✅ Company deleted successfully." 
                    : "✅ Firma erfolgreich gelöscht.";
                await LoadCompaniesAsync();
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Error deleting company: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task MoveCompanyUpAsync()
    {
        if (SelectedCompany == null) return;

        try
        {
            await _companyService.MoveCompanyUpAsync(SelectedCompany.CompanyId, _session.CurrentUserId);
            await LoadCompaniesAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Error moving company: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task MoveCompanyDownAsync()
    {
        if (SelectedCompany == null) return;

        try
        {
            await _companyService.MoveCompanyDownAsync(SelectedCompany.CompanyId, _session.CurrentUserId);
            await LoadCompaniesAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Error moving company: {ex.Message}";
        }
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
