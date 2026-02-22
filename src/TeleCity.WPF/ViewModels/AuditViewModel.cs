using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Enums;
using TeleCity.WPF.Services;

namespace TeleCity.WPF.ViewModels;

public partial class AuditViewModel : ObservableObject, IAsyncLoadable
{
    private readonly IAuditService  _audit;
    private readonly SessionContext _session;

    [ObservableProperty] private ObservableCollection<AuditLogRow> _logs = new();
    [ObservableProperty] private DateTime  _filterFrom    = DateTime.Today.AddDays(-30);
    [ObservableProperty] private DateTime  _filterTo      = DateTime.Today;
    [ObservableProperty] private string    _filterUsername = string.Empty;
    [ObservableProperty] private string    _statusMessage  = string.Empty;
    [ObservableProperty] private bool      _isBusy;

    public List<string> ActionTypes { get; } = new()
    {
        "(Alle)",
        "Login", "Logout", "CreateRecord", "UpdateRecord", "CancelRecord",
        "CreateDebt", "RepayDebt", "MarkDebtPaid", "CorrectDebt",
        "CreateFundAccount", "CreateFundTransaction",
        "ExportExcel", "ExportPdf", "ImportData",
        "BackupCreated", "RestorePerformed", "UserCreated", "UserUpdated", "SettingsChanged"
    };
    [ObservableProperty] private string _selectedActionType = "(Alle)";

    public AuditViewModel(IAuditService audit, SessionContext session)
    {
        _audit   = audit;
        _session = session;
    }

    public async Task LoadAsync() => await SearchAsync();

    [RelayCommand]
    private async Task SearchAsync()
    {
        IsBusy = true;
        try
        {
            AuditActionType? actionFilter = null;
            if (SelectedActionType != "(Alle)" &&
                Enum.TryParse<AuditActionType>(SelectedActionType, out var parsed))
                actionFilter = parsed;

            var results = await _audit.GetLogsAsync(
                FilterFrom.Date,
                FilterTo.Date.AddDays(1),   // inclusive end
                FilterUsername,
                actionFilter);

            Logs.Clear();
            foreach (var l in results) Logs.Add(new AuditLogRow(l));
            StatusMessage = $"{results.Count} Einträge";
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private void ClearFilters()
    {
        FilterFrom         = DateTime.Today.AddDays(-30);
        FilterTo           = DateTime.Today;
        FilterUsername     = string.Empty;
        SelectedActionType = "(Alle)";
    }
}

public class AuditLogRow
{
    private static readonly CultureInfo De = new("de-DE");
    public string DateTime { get; }
    public string Username { get; }
    public string Role     { get; }
    public string Device   { get; }
    public string Action   { get; }
    public string Entity   { get; }
    public string EntityId { get; }
    public string Amount   { get; }

    public AuditLogRow(TeleCity.Domain.Entities.AuditLog l)
    {
        DateTime = l.CreatedAtLocal.ToString("dd.MM.yyyy HH:mm:ss");
        Username = l.User?.Username ?? $"User#{l.UserId}";
        Role     = l.Role;
        Device   = l.DeviceName;
        Action   = l.ActionType.ToString();
        Entity   = l.EntityType;
        EntityId = l.EntityId ?? string.Empty;
        Amount   = l.AmountCents.HasValue
            ? $"{(l.AmountCents.Value / 100m).ToString("N2", De)} €"
            : string.Empty;
    }
}
