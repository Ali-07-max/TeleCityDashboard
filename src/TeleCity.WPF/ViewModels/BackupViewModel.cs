using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Windows;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Enums;
using TeleCity.WPF.Services;

namespace TeleCity.WPF.ViewModels;

public partial class BackupViewModel : ObservableObject, IAsyncLoadable
{
    private readonly IBackupService  _backup;
    private readonly IAuditService   _audit;
    private readonly SessionContext  _session;

    [ObservableProperty] private ObservableCollection<BackupInfo> _backups = new();
    [ObservableProperty] private BackupInfo? _selectedBackup;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool   _isBusy;

    public BackupViewModel(IBackupService backup, IAuditService audit, SessionContext session)
    {
        _backup  = backup;
        _audit   = audit;
        _session = session;
    }

    public async Task LoadAsync() => await RefreshListAsync();

    [RelayCommand]
    private async Task RefreshListAsync()
    {
        IsBusy = true;
        try
        {
            var list = await _backup.GetAvailableBackupsAsync(_session.BackupFolder);
            Backups.Clear();
            foreach (var b in list) Backups.Add(b);
            StatusMessage = $"{list.Count} Sicherung(en) verfügbar.";
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task CreateManualBackupAsync()
    {
        if (string.IsNullOrWhiteSpace(_session.DbPath))
        {
            StatusMessage = "❌ Datenbankpfad nicht konfiguriert.";
            return;
        }

        IsBusy = true;
        try
        {
            var path = await _backup.CreateBackupAsync(_session.DbPath, _session.BackupFolder);
            await _audit.LogAsync(_session.CurrentUserId, _session.CurrentRole,
                AuditActionType.BackupCreated, "Database", null, null, null, new { path });
            await RefreshListAsync();
            StatusMessage = $"✅ Sicherung erstellt: {path}";
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task RestoreAsync()
    {
        if (SelectedBackup == null) return;

        var confirm = MessageBox.Show(
            $"Datenbank wiederherstellen aus:\n{SelectedBackup.FilePath}\n\n" +
            "⚠️  Alle Daten seit dieser Sicherung gehen verloren!\n\nFortfahren?",
            "Sicherung wiederherstellen",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes) return;

        IsBusy = true;
        try
        {
            await _backup.RestoreBackupAsync(SelectedBackup.FilePath, _session.DbPath);
            await _audit.LogAsync(_session.CurrentUserId, _session.CurrentRole,
                AuditActionType.RestorePerformed, "Database", null, null,
                null, new { RestoredFrom = SelectedBackup.FilePath });
            StatusMessage = "✅ Wiederhergestellt. Bitte die Anwendung jetzt neu starten.";
            MessageBox.Show(
                "Wiederherstellung erfolgreich!\n\nBitte starten Sie die Anwendung neu.",
                "Neustart erforderlich",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }
}
