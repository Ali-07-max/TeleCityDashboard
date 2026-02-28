using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;
using TeleCity.WPF.Services;

namespace TeleCity.WPF.ViewModels;

public partial class FundsViewModel : ObservableObject, IAsyncLoadable
{
    private readonly IFundService _fundService;
    private readonly SessionContext _session;
    private static readonly CultureInfo De = new("de-DE");

    [ObservableProperty] private ObservableCollection<FundAccountItem> _accounts = new();
    [ObservableProperty] private FundAccountItem? _selectedAccount;
    [ObservableProperty] private ObservableCollection<FundTxRow> _history = new();
    [ObservableProperty] private string _newPersonName    = string.Empty;
    [ObservableProperty] private string _newPersonContact = string.Empty;
    [ObservableProperty] private string _txAmount         = "0";
    [ObservableProperty] private string _txNote           = string.Empty;
    [ObservableProperty] private DateTime _txDate         = DateTime.Today;
    [ObservableProperty] private string _statusMessage    = string.Empty;
    [ObservableProperty] private bool   _isBusy;
    [ObservableProperty] private bool   _showAccountForm;

    public bool CanEdit => _session.IsOwner && !App.Session.DatabaseCorrupted;

    public FundsViewModel(IFundService fundService, SessionContext session)
    {
        _fundService = fundService;
        _session     = session;
    }

    public async Task LoadAsync() => await LoadAccountsAsync();

    [RelayCommand]
    private async Task LoadAccountsAsync()
    {
        IsBusy = true;
        try
        {
            var all = await _fundService.GetAllAccountsAsync();
            Accounts.Clear();
            foreach (var a in all) Accounts.Add(new FundAccountItem(a));
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    partial void OnSelectedAccountChanged(FundAccountItem? value) => _ = LoadHistoryAsync(value);

    private async Task LoadHistoryAsync(FundAccountItem? item)
    {
        History.Clear();
        if (item == null) return;
        var txs = await _fundService.GetTransactionHistoryAsync(item.AccountId);
        foreach (var t in txs) History.Add(new FundTxRow(t));
    }

    [RelayCommand]
    private void ToggleAccountForm() => ShowAccountForm = !ShowAccountForm;

    [RelayCommand]
    private async Task CreateAccountAsync()
    {
        if (!CanEdit) { StatusMessage = "❌ Kein Zugriff."; return; }
        if (string.IsNullOrWhiteSpace(NewPersonName)) { StatusMessage = "Name erforderlich."; return; }
        IsBusy = true;
        try
        {
            await _fundService.CreateAccountAsync(NewPersonName, NewPersonContact, _session.CurrentUserId);
            NewPersonName = NewPersonContact = string.Empty;
            ShowAccountForm = false;
            await LoadAccountsAsync();
            StatusMessage = "✅ Konto angelegt.";

            // Record local change to prevent self-triggered refresh (multi-PC sync)
            App.MainWindowInstance?.RecordLocalChange();
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task AddReceiveAsync()
    {
        if (SelectedAccount == null || !CanEdit) return;
        await AddTxAsync(FundTransactionType.Receive);
    }

    [RelayCommand]
    private async Task AddReturnAsync()
    {
        if (SelectedAccount == null || !CanEdit) return;
        await AddTxAsync(FundTransactionType.Return);
    }

    [RelayCommand]
    private async Task AddCorrectionAsync()
    {
        if (SelectedAccount == null || !CanEdit) return;
        await AddTxAsync(FundTransactionType.Correction);
    }

    private async Task AddTxAsync(FundTransactionType type)
    {
        IsBusy = true;
        try
        {
            await _fundService.AddTransactionAsync(
                SelectedAccount!.AccountId, TxDate, type,
                ParseCents(TxAmount), TxNote, _session.CurrentUserId);
            TxAmount = "0"; TxNote = string.Empty;
            await LoadAccountsAsync();
            await LoadHistoryAsync(SelectedAccount);
            StatusMessage = "✅ Buchung gespeichert.";

            // Record local change to prevent self-triggered refresh (multi-PC sync)
            App.MainWindowInstance?.RecordLocalChange();
        }
        catch (TimeoutException) { StatusMessage = "❌ DB-Sperre. Bitte kurz warten."; }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private static long ParseCents(string s)
    {
        try
        {
            var n = (s ?? "0").Replace(",", ".").Trim();
            return decimal.TryParse(n, NumberStyles.Any, CultureInfo.InvariantCulture, out var d)
                ? (long)Math.Round(d * 100) : 0;
        }
        catch
        {
            // If parsing fails, return 0 instead of crashing
            return 0;
        }
    }
}

public class FundAccountItem
{
    private static readonly CultureInfo De = new("de-DE");
    public int    AccountId   { get; }
    public string PersonName  { get; }
    public long   BalanceCents { get; }
    public string Balance     { get; }

    public FundAccountItem(FundAccount a)
    {
        AccountId    = a.FundAccountId;
        PersonName   = a.PersonName;
        BalanceCents = a.CurrentBalanceCents;
        var v = BalanceCents / 100m;
        Balance = v < 0 ? $"({Math.Abs(v).ToString("N2", De)} €)" : $"{v.ToString("N2", De)} €";
    }
}

public class FundTxRow
{
    private static readonly CultureInfo De = new("de-DE");
    public string Date   { get; }
    public string Type   { get; }
    public string Amount { get; }
    public string Note   { get; }

    public FundTxRow(FundTransaction t)
    {
        Date = t.Date.ToString("dd.MM.yyyy");
        Type = t.Type switch
        {
            FundTransactionType.Receive    => "Empfangen",
            FundTransactionType.Return     => "Zurückgegeben",
            FundTransactionType.Correction => "Korrektur",
            _                              => t.Type.ToString()
        };
        var v = t.AmountCents / 100m;
        Amount = v < 0 ? $"({Math.Abs(v).ToString("N2", De)} €)" : $"{v.ToString("N2", De)} €";
        Note   = t.Note ?? string.Empty;
    }
}
