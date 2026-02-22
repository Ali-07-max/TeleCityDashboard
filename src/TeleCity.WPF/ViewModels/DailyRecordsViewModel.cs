using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.WPF.Services;

namespace TeleCity.WPF.ViewModels;

public partial class DailyRecordsViewModel : ObservableObject, IAsyncLoadable
{
    private readonly IDailyRecordService _recordService;
    private readonly IExcelExportService _excel;
    private readonly IPdfExportService   _pdf;
    private readonly SessionContext      _session;
    private static readonly CultureInfo De = new("de-DE");

    [ObservableProperty] private int  _selectedYear  = DateTime.Today.Year;
    [ObservableProperty] private int  _selectedMonth = DateTime.Today.Month;
    [ObservableProperty] private ObservableCollection<DailyRecordRow> _records = new();
    [ObservableProperty] private string _statusMessage       = string.Empty;
    [ObservableProperty] private long   _monthTotalCents;
    [ObservableProperty] private string _monthTotalFormatted = string.Empty;
    [ObservableProperty] private string _recordCountText     = string.Empty;
    [ObservableProperty] private long   _monthDifferenceCents;
    [ObservableProperty] private string _monthDifferenceFormatted = string.Empty;
    [ObservableProperty] private bool   _isBusy;

    public List<int> Years      { get; } = Enumerable.Range(2020, DateTime.Today.Year - 2019).Reverse().ToList();
    public List<string> MonthNames { get; } = new()
    {
        "Januar","Februar","März","April","Mai","Juni",
        "Juli","August","September","Oktober","November","Dezember"
    };

    // Zero-based index (0=January) for the ComboBox
    public int SelectedMonthIndex
    {
        get => SelectedMonth - 1;
        set => SelectedMonth = value + 1;
    }

    public DailyRecordsViewModel(IDailyRecordService recordService,
        IExcelExportService excel, IPdfExportService pdf, SessionContext session)
    {
        _recordService = recordService;
        _excel         = excel;
        _pdf           = pdf;
        _session       = session;
    }

    public async Task LoadAsync() => await RefreshRecordsAsync(DateTime.Today.Year, DateTime.Today.Month);

    private async Task RefreshRecordsAsync(int year, int month)
    {
        SelectedYear  = year;
        SelectedMonth = month;
        await LoadRecordsAsync();
    }

    [RelayCommand(CanExecute = nameof(CanLoad))]
    private async Task Load()
    {
        await LoadRecordsAsync();
    }
    private bool CanLoad() => !IsBusy;

    private async Task LoadRecordsAsync()
    {
        IsBusy = true;
        StatusMessage = string.Empty;
        try
        {
            var data = await _recordService.GetByMonthAsync(SelectedYear, SelectedMonth);
            Records.Clear();
            foreach (var r in data) Records.Add(new DailyRecordRow(r));

            MonthTotalCents     = data.Sum(r => r.TotalCents);
            MonthTotalFormatted = FormatMoney(MonthTotalCents);
            MonthDifferenceCents = data.Sum(r => r.DifferenceCents);
            MonthDifferenceFormatted = FormatMoney(MonthDifferenceCents);
            RecordCountText     = $"{data.Count} Einträge";
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ExportExcelAsync()
    {
        if (string.IsNullOrWhiteSpace(_session.BackupFolder))
        { StatusMessage = "❌ OneDrive-Ordner nicht konfiguriert."; return; }
        IsBusy = true;
        try
        {
            var path = await _excel.ExportMonthlyAsync(SelectedYear, SelectedMonth, _session.BackupFolder);
            StatusMessage = $"✅ Excel: {path}";
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ExportPdfAsync()
    {
        if (string.IsNullOrWhiteSpace(_session.BackupFolder))
        { StatusMessage = "❌ OneDrive-Ordner nicht konfiguriert."; return; }
        IsBusy = true;
        try
        {
            var path = await _pdf.ExportMonthlyAsync(SelectedYear, SelectedMonth, _session.BackupFolder);
            StatusMessage = $"✅ PDF: {path}";
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private static string FormatMoney(long cents)
    {
        var v = cents / 100m;
        return v < 0 ? $"({Math.Abs(v).ToString("N2", De)} €)" : $"{v.ToString("N2", De)} €";
    }
}

public class DailyRecordRow
{
    private static readonly CultureInfo De = new("de-DE");

    public string DateDisplay  { get; }
    public string DemcomIncome { get; }
    public string DemcomExpense{ get; }
    public string ATGIncome    { get; }
    public string ATGExpense   { get; }
    public string WesternUnion { get; }
    public string MoneyGram    { get; }
    public string RIA          { get; }
    public string Sonstige     { get; }
    public string Telfaz       { get; }
    public string Ausgaben     { get; }
    public string Schulden     { get; }
    public string Schuldner    { get; }
    public string EcPayments   { get; }
    public string Kaase        { get; }
    public string Total        { get; }
    public string Difference   { get; }
    public long   TotalCents   { get; }
    public long   DifferenceCents { get; }
    public bool   IsTotalNegative => TotalCents < 0;
    public bool   IsDifferenceNegative => DifferenceCents < 0;

    public DailyRecordRow(DailyRecord r)
    {
        DateDisplay   = r.Date.ToString("dd.MM.yyyy");
        DemcomIncome  = F(r.DemcomIncomeCents);
        DemcomExpense = F(r.DemcomExpenseCents);
        ATGIncome     = F(r.ATGIncomeCents);
        ATGExpense    = F(r.ATGExpenseCents);
        WesternUnion  = F(r.WesternUnionCents);
        MoneyGram     = F(r.MoneyGramCents);
        RIA           = F(r.RIACents);
        Sonstige      = F(r.SonstigeCents);
        Telfaz        = F(r.TelfazCents);
        Ausgaben      = F(r.AusgabenCents);
        Schulden      = F(r.SchuldenCents);
        Schuldner     = r.SchuldnerInfo;
        EcPayments    = F(r.EcPaymentsCents);
        Kaase         = F(r.KaaseCents);
        TotalCents    = r.TotalCents;
        Total         = F(r.TotalCents);
        DifferenceCents = r.DifferenceCents;
        Difference    = F(r.DifferenceCents);
    }

    private static string F(long cents)
    {
        if (cents == 0) return "-";
        var v = cents / 100m;
        return v < 0 ? $"({Math.Abs(v).ToString("N2", De)} €)" : $"{v.ToString("N2", De)} €";
    }
}
