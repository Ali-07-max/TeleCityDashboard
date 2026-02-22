using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace TeleCity.WPF.ViewModels;

/// <summary>
/// Collects OneDrive folder path and initial owner credentials from the user.
/// It does NOT touch the database — database initialization and owner account
/// creation happen in App.xaml.cs using the production DI host, which is built
/// AFTER this wizard completes with the correct OneDrive path already saved.
/// </summary>
public partial class FirstRunViewModel : ObservableObject
{
    public event Action? SetupCompleted;

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(FolderIsValid))]
    private string _selectedFolder = string.Empty;

    [ObservableProperty] private string _ownerUsername    = "owner";
    [ObservableProperty] private string _validationMessage = string.Empty;
    [ObservableProperty] private string _errorMessage     = string.Empty;
    [ObservableProperty] private bool   _isBusy;

    public bool FolderIsValid =>
        !string.IsNullOrWhiteSpace(SelectedFolder) && Directory.Exists(SelectedFolder);

    // Set from code-behind (PasswordBox — cannot data-bind for security)
    public string OwnerPasswordInput   { get; set; } = string.Empty;
    public string OwnerPasswordConfirm { get; set; } = string.Empty;

    public FirstRunViewModel()
    {
        // Auto-detect OneDrive root folder from environment variables
        var detected = DetectOneDrivePath();
        if (!string.IsNullOrWhiteSpace(detected))
        {
            SelectedFolder = detected;
            ValidateFolder();
        }
    }

    [RelayCommand]
    private void Browse()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "OneDrive-Ordner für die TeleCity-Datenbank auswählen",
            InitialDirectory = string.IsNullOrEmpty(SelectedFolder) ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) : SelectedFolder
        };
        
        if (dialog.ShowDialog() == true)
        {
            SelectedFolder = dialog.FolderName;
            ValidateFolder();
        }
    }

    [RelayCommand]
    public async Task FinishAsync()
    {
        await Task.CompletedTask;
        ErrorMessage = string.Empty;

        // Validate folder
        if (!FolderIsValid)
        {
            ErrorMessage = "Bitte einen gültigen OneDrive-Ordner auswählen.";
            return;
        }

        // Validate credentials
        if (string.IsNullOrWhiteSpace(OwnerUsername))
        {
            ErrorMessage = "Benutzername ist erforderlich.";
            return;
        }
        if (string.IsNullOrWhiteSpace(OwnerPasswordInput))
        {
            ErrorMessage = "Passwort ist erforderlich.";
            return;
        }
        if (OwnerPasswordInput != OwnerPasswordConfirm)
        {
            ErrorMessage = "Passwörter stimmen nicht überein.";
            return;
        }
        if (OwnerPasswordInput.Length < 6)
        {
            ErrorMessage = "Passwort muss mindestens 6 Zeichen lang sein.";
            return;
        }

        IsBusy = true;
        try
        {
            // Persist the chosen OneDrive path to appsettings.json.
            // The production DI host (built in App.xaml.cs after this wizard
            // closes) will read this path and point the DbContext there.
            SaveOneDrivePath(SelectedFolder);

            // Signal App.xaml.cs to proceed — it will:
            //   1. Build the production host with the real OneDrive DB path
            //   2. Run MigrateAsync() to create all tables
            //   3. Create the owner account using OwnerUsername / OwnerPasswordInput
            SetupCompleted?.Invoke();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Fehler bei der Einrichtung: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void ValidateFolder()
    {
        if (string.IsNullOrWhiteSpace(SelectedFolder))
        {
            ValidationMessage = "Bitte einen Ordner auswählen.";
        }
        else if (!Directory.Exists(SelectedFolder))
        {
            ValidationMessage = "❌ Ordner nicht gefunden.";
        }
        else if (!IsOneDrivePath(SelectedFolder))
        {
            ValidationMessage = "⚠️ Warnung: Dieser Ordner scheint kein OneDrive-Ordner zu sein. " +
                                 "Bitte sicherstellen, dass er zwischen allen PCs synchronisiert wird.";
        }
        else
        {
            ValidationMessage = $"✅ OneDrive-Ordner erkannt: {SelectedFolder}";
        }
    }

    private static bool IsOneDrivePath(string path)
    {
        var lower = path.ToLowerInvariant();
        return lower.Contains("onedrive") || lower.Contains("skydrive");
    }

    private static string DetectOneDrivePath()
    {
        var vars = new[]
        {
            "OneDrive", "OneDriveConsumer", "OneDriveCommercial"
        };
        foreach (var v in vars)
        {
            var p = Environment.GetEnvironmentVariable(v);
            if (!string.IsNullOrWhiteSpace(p) && Directory.Exists(p))
                return p;
        }
        var fallback = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "OneDrive");
        return Directory.Exists(fallback) ? fallback : string.Empty;
    }

    private static void SaveOneDrivePath(string path)
    {
        // Save to user-writable APPDATA folder, not Program Files
        var appDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TeleCityDashboard");
        Directory.CreateDirectory(appDataFolder);
        
        var settingsFile = Path.Combine(appDataFolder, "settings.json");
        
        // Create or update the settings file
        JObject parsed;
        if (File.Exists(settingsFile))
        {
            var text = File.ReadAllText(settingsFile);
            parsed = JObject.Parse(text);
        }
        else
        {
            // Start with default settings
            parsed = new JObject
            {
                ["TeleCity"] = new JObject
                {
                    ["OneDriveFolderPath"] = "",
                    ["BackupRetentionDays"] = 30,
                    ["LockTimeoutSeconds"] = 15,
                    ["StaleLockTimeoutSeconds"] = 30,
                    ["ShowAllDaysInMonth"] = false,
                    ["Language"] = "de"
                },
                ["Serilog"] = new JObject
                {
                    ["MinimumLevel"] = new JObject
                    {
                        ["Default"] = "Information",
                        ["Override"] = new JObject
                        {
                            ["Microsoft"] = "Warning",
                            ["Microsoft.EntityFrameworkCore"] = "Warning"
                        }
                    }
                }
            };
        }
        
        parsed["TeleCity"]!["OneDriveFolderPath"] = path;
        File.WriteAllText(settingsFile, parsed.ToString(Formatting.Indented));
    }
}
