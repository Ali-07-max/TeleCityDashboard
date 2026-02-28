using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;
using TeleCity.WPF.Services;

namespace TeleCity.WPF.ViewModels;

public partial class DebtsViewModel : ObservableObject, IAsyncLoadable
{
    private readonly IDebtService _debtService;
    private readonly SessionContext _session;
    private static readonly CultureInfo De = new("de-DE");

    // Debtor list
    [ObservableProperty] private ObservableCollection<DebtorItem> _debtors = new();
    [ObservableProperty] private DebtorItem? _selectedDebtor;
    [ObservableProperty] private ObservableCollection<DebtTxRow> _history = new();

    // New Debtor form
    [ObservableProperty] private string _newDebtorName    = string.Empty;
    [ObservableProperty] private string _newDebtorContact = string.Empty;

    // Edit Debtor form
    [ObservableProperty] private bool _showEditDebtorForm;
    [ObservableProperty] private string _editDebtorName = string.Empty;
    [ObservableProperty] private string _editDebtorContact = string.Empty;

    // Transaction form
    [ObservableProperty] private string   _txAmount = "0";
    [ObservableProperty] private string   _txNote   = string.Empty;
    [ObservableProperty] private DateTime _txDate   = DateTime.Today;

    // State
    [ObservableProperty] private string _statusMessage  = string.Empty;
    [ObservableProperty] private bool   _isBusy;
    [ObservableProperty] private bool   _showDebtorForm;

    public bool IsOwner => _session.IsOwner;
    public bool CanEdit => !App.Session.DatabaseCorrupted;

    public async Task LoadAsync() => await LoadDebtorsAsync();

    [RelayCommand]
    private async Task LoadDebtorsAsync()
    {
        IsBusy = true;
        try
        {
            var all = await _debtService.GetAllDebtorsAsync();
            Debtors.Clear();
            foreach (var d in all)
                Debtors.Add(new DebtorItem(d));
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    partial void OnSelectedDebtorChanged(DebtorItem? value)
    {
        ShowEditDebtorForm = false;
        _ = LoadHistoryAsync(value);
    }

    private async Task LoadHistoryAsync(DebtorItem? item)
    {
        History.Clear();
        if (item == null) return;
        var txs = await _debtService.GetTransactionHistoryAsync(item.DebtorId);
        foreach (var t in txs)
            History.Add(new DebtTxRow(t));
    }

    [RelayCommand]
    private void ToggleDebtorForm() => ShowDebtorForm = !ShowDebtorForm;

    [RelayCommand]
    private async Task CreateDebtorAsync()
    {
        if (string.IsNullOrWhiteSpace(NewDebtorName))
        {
            StatusMessage = "Name ist erforderlich."; return;
        }
        IsBusy = true;
        try
        {
            await _debtService.CreateDebtorAsync(NewDebtorName, NewDebtorContact, _session.CurrentUserId);
            NewDebtorName = NewDebtorContact = string.Empty;
            ShowDebtorForm = false;
            await LoadDebtorsAsync();
            StatusMessage = "✅ Schuldner angelegt.";

            // Record local change to prevent self-triggered refresh (multi-PC sync)
            App.MainWindowInstance?.RecordLocalChange();
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    // Edit Debtor functionality
    [RelayCommand]
    private void ToggleEditDebtorForm()
    {
        if (SelectedDebtor == null) return;
        
        if (!ShowEditDebtorForm)
        {
            // Load current values into edit form
            EditDebtorName = SelectedDebtor.Name;
            EditDebtorContact = SelectedDebtor.ContactInfo;
        }
        ShowEditDebtorForm = !ShowEditDebtorForm;
    }

    [RelayCommand]
    private async Task UpdateDebtorAsync()
    {
        if (SelectedDebtor == null) return;
        
        if (string.IsNullOrWhiteSpace(EditDebtorName))
        {
            StatusMessage = "Name ist erforderlich."; return;
        }

        if (!CanEdit) { StatusMessage = "❌ Schreibzugriff gesperrt."; return; }

        IsBusy = true;
        try
        {
            await _debtService.UpdateDebtorAsync(
                SelectedDebtor.DebtorId,
                EditDebtorName,
                EditDebtorContact,
                _session.CurrentUserId);

            ShowEditDebtorForm = false;
            await LoadDebtorsAsync();
            
            // Refresh selected debtor
            SelectedDebtor = Debtors.FirstOrDefault(d => d.DebtorId == SelectedDebtor.DebtorId);
            StatusMessage = "✅ Schuldner aktualisiert.";

            // Record local change to prevent self-triggered refresh (multi-PC sync)
            App.MainWindowInstance?.RecordLocalChange();
        }
        catch (TimeoutException) { StatusMessage = "❌ DB-Sperre. Bitte kurz warten."; }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task IssueDebtAsync()
    {
        if (SelectedDebtor == null) return;
        await ExecuteTxAsync(() => _debtService.IssueDebtAsync(
            SelectedDebtor.DebtorId, TxDate, ParseCents(TxAmount), TxNote, _session.CurrentUserId));
    }

    [RelayCommand]
    private async Task RepayDebtAsync()
    {
        if (SelectedDebtor == null) return;
        await ExecuteTxAsync(() => _debtService.RepayDebtAsync(
            SelectedDebtor.DebtorId, TxDate, ParseCents(TxAmount), TxNote, _session.CurrentUserId));
    }

    [RelayCommand]
    private async Task MarkPaidAsync()
    {
        if (SelectedDebtor == null) return;
        await ExecuteTxAsync(() => _debtService.MarkPaidAsync(
            SelectedDebtor.DebtorId, TxDate, TxNote, _session.CurrentUserId));
    }

    [RelayCommand]
    private async Task AddCorrectionAsync()
    {
        if (SelectedDebtor == null || !IsOwner) return;
        await ExecuteTxAsync(() => _debtService.AddCorrectionAsync(
            SelectedDebtor.DebtorId, TxDate, ParseCents(TxAmount), TxNote, _session.CurrentUserId));
    }

    private async Task ExecuteTxAsync(Func<Task<DebtTransaction>> action)
    {
        if (!CanEdit) { StatusMessage = "❌ Schreibzugriff gesperrt."; return; }
        IsBusy = true;
        try
        {
            await action();
            TxAmount = "0"; TxNote = string.Empty;
            await LoadDebtorsAsync();
            if (SelectedDebtor != null)
            {
                var refreshed = Debtors.FirstOrDefault(d => d.DebtorId == SelectedDebtor.DebtorId);
                SelectedDebtor = refreshed;
            }
            StatusMessage = "✅ Buchung gespeichert.";

            // Record local change to prevent self-triggered refresh (multi-PC sync)
            App.MainWindowInstance?.RecordLocalChange();
        }
        catch (TimeoutException) { StatusMessage = "❌ DB-Sperre. Bitte kurz warten."; }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private static long ParseCents(string input)
    {
        try
        {
            var norm = (input ?? "0").Replace(",", ".").Trim();
            return decimal.TryParse(norm, NumberStyles.Any, CultureInfo.InvariantCulture, out var d)
                ? (long)Math.Round(d * 100) : 0;
        }
        catch
        {
            // If parsing fails, return 0 instead of crashing
            return 0;
        }
    }

    public DebtsViewModel(IDebtService debtService, SessionContext session)
    {
        _debtService = debtService; _session = session;
    }
}

public class DebtorItem
{
    private static readonly CultureInfo De = new("de-DE");

    public int    DebtorId    { get; }
    public string Name        { get; }
    public string ContactInfo { get; }
    public long   BalanceCents{ get; }
    public string Balance     { get; }
    public string DisplayName => $"{Name} ({Balance})";

    public DebtorItem(Debtor d)
    {
        DebtorId    = d.DebtorId;
        Name        = d.Name;
        ContactInfo = d.ContactInfo ?? string.Empty;
        BalanceCents= d.Account?.OutstandingBalanceCents ?? 0;
        var v = BalanceCents / 100m;
        Balance = v < 0
            ? $"({Math.Abs(v).ToString("N2", De)} €)"
            : $"{v.ToString("N2", De)} €";
    }
}

public class DebtTxRow
{
    private static readonly CultureInfo De = new("de-DE");

    public string Date   { get; }
    public string Type   { get; }
    public string Amount { get; }
    public string Note   { get; }

    public DebtTxRow(DebtTransaction t)
    {
        Date   = t.Date.ToString("dd.MM.yyyy");
        Type   = t.Type switch
        {
            DebtTransactionType.Issue       => "Schuld ausgestellt",
            DebtTransactionType.Repayment   => "Rückzahlung",
            DebtTransactionType.PaidBalance => "Vollständig bezahlt",
            DebtTransactionType.Correction  => "Korrektur",
            _                               => t.Type.ToString()
        };
        var v = t.AmountCents / 100m;
        Amount = v < 0
            ? $"({Math.Abs(v).ToString("N2", De)} €)"
            : $"{v.ToString("N2", De)} €";
        Note = t.Note ?? string.Empty;
    }
}
