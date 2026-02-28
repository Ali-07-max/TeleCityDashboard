using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;
using TeleCity.WPF.Services;

namespace TeleCity.WPF.ViewModels;

public partial class DailyRecordsViewModel : ObservableObject, IAsyncLoadable
{
    private readonly IDailyRecordService _recordService;
    private readonly IExcelExportService _excel;
    private readonly IPdfExportService   _pdf;
    private readonly ICompanyService     _companyService;
    private readonly SessionContext      _session;
    private static readonly CultureInfo De = new("de-DE");

    [ObservableProperty] private int  _selectedYear  = DateTime.Today.Year;
    [ObservableProperty] private int  _selectedMonth = DateTime.Today.Month;
    [ObservableProperty] private ObservableCollection<DailyRecordRow> _records = new();
    [ObservableProperty] private ObservableCollection<Company> _activeCompanies = new();
    [ObservableProperty] private string _statusMessage       = string.Empty;
    [ObservableProperty] private long   _monthTotalCents;
    [ObservableProperty] private string _monthTotalFormatted = string.Empty;
    [ObservableProperty] private string _recordCountText     = string.Empty;
    [ObservableProperty] private long   _monthDifferenceCents;
    [ObservableProperty] private string _monthDifferenceFormatted = string.Empty;
    [ObservableProperty] private bool   _isBusy;

    // Company totals
    [ObservableProperty] private ObservableCollection<CompanyTotalItem> _companyTotals = new();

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
        IExcelExportService excel, IPdfExportService pdf, 
        ICompanyService companyService, SessionContext session)
    {
        _recordService = recordService;
        _excel         = excel;
        _pdf           = pdf;
        _companyService = companyService;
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
            // Load active companies first
            var companies = await _companyService.GetActiveCompaniesAsync();
            ActiveCompanies = new ObservableCollection<Company>(
                companies.OrderBy(c => c.DisplayOrder));
            
            System.Diagnostics.Debug.WriteLine($"[DailyRecordsViewModel] Loaded {ActiveCompanies.Count} active companies");
            
            var data = await _recordService.GetByMonthAsync(SelectedYear, SelectedMonth);
            System.Diagnostics.Debug.WriteLine($"[DailyRecordsViewModel] Got {data.Count} records from service");
            
            Records.Clear();
            foreach (var r in data) 
            {
                var row = new DailyRecordRow(r, ActiveCompanies.ToList());
                System.Diagnostics.Debug.WriteLine($"[DailyRecordsViewModel] Created row for {r.Date:yyyy-MM-dd} with {row.CompanyBalanceList.Count} company balances");
                Records.Add(row);
            }

            MonthTotalCents     = data.Sum(r => r.TotalCents);
            MonthTotalFormatted = FormatMoney(MonthTotalCents);
            MonthDifferenceCents = data.Sum(r => r.DifferenceCents);
            MonthDifferenceFormatted = FormatMoney(MonthDifferenceCents);
            RecordCountText     = $"{data.Count} Einträge";
            
            // Compute company totals
            ComputeCompanyTotals(data, ActiveCompanies.ToList());
            
            System.Diagnostics.Debug.WriteLine($"[DailyRecordsViewModel] Month Total: {MonthTotalFormatted}");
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

    private void ComputeCompanyTotals(List<DailyRecord> records, List<Company> companies)
    {
        CompanyTotals.Clear();
        
        foreach (var company in companies)
        {
            var totalIncome = 0L;
            var totalExpense = 0L;
            
            foreach (var record in records)
            {
                var balances = record.CompanyBalances ?? new List<DailyRecordCompanyBalance>();
                var balance = balances.FirstOrDefault(b => b.CompanyId == company.CompanyId);
                if (balance != null)
                {
                    totalIncome += balance.IncomeCents;
                    totalExpense += balance.ExpenseCents;
                }
            }
            
            var item = new CompanyTotalItem
            {
                CompanyId = company.CompanyId,
                CompanyName = company.DisplayName,
                CompanyType = company.Type,
                TotalIncomeCents = totalIncome,
                TotalExpenseCents = totalExpense,
                TotalIncomeFormatted = totalIncome != 0 ? FormatMoney(totalIncome) : "-",
                TotalExpenseFormatted = totalExpense != 0 ? FormatMoney(totalExpense) : "-",
                NetFormatted = FormatMoney(totalIncome - totalExpense)
            };
            
            CompanyTotals.Add(item);
            System.Diagnostics.Debug.WriteLine($"[DailyRecordsViewModel] Company {company.DisplayName}: Income={totalIncome}, Expense={totalExpense}");
        }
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
    
    // Dynamic company data
    public Dictionary<int, CompanyBalanceData> CompanyBalances { get; } = new();
    
    public List<CompanyBalanceData> CompanyBalanceList { get; }

    public DailyRecordRow(DailyRecord r, List<Company> activeCompanies)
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
        
        // Build company balance list for dynamic columns - always create entries for all active companies
        CompanyBalanceList = new List<CompanyBalanceData>();
        
        // Ensure CompanyBalances list is initialized (defensive coding)
        var recordBalances = r.CompanyBalances ?? new List<DailyRecordCompanyBalance>();
        
        System.Diagnostics.Debug.WriteLine($"[DailyRecordRow] Processing {activeCompanies.Count} companies, record has {recordBalances.Count} balances");
        
        foreach (var company in activeCompanies)
        {
            var balance = recordBalances.FirstOrDefault(b => b.CompanyId == company.CompanyId);
            var data = new CompanyBalanceData
            {
                CompanyId = company.CompanyId,
                CompanyName = company.DisplayName,
                CompanyType = company.Type,
                Income = balance != null && balance.IncomeCents != 0 ? F(balance.IncomeCents) : "-",
                Expense = balance != null && balance.ExpenseCents != 0 ? F(balance.ExpenseCents) : "-",
                IncomeCents = balance?.IncomeCents ?? 0,
                ExpenseCents = balance?.ExpenseCents ?? 0
            };
            CompanyBalanceList.Add(data);
            CompanyBalances[company.CompanyId] = data;
            
            System.Diagnostics.Debug.WriteLine($"[DailyRecordRow] Company {company.DisplayName}: Income={data.IncomeCents}, Expense={data.ExpenseCents}");
        }
    }

    private static string F(long cents)
    {
        if (cents == 0) return "-";
        var v = cents / 100m;
        return v < 0 ? $"({Math.Abs(v).ToString("N2", De)} €)" : $"{v.ToString("N2", De)} €";
    }
}

public class CompanyBalanceData
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public CompanyType CompanyType { get; set; }
    public string Income { get; set; } = "-";
    public string Expense { get; set; } = "-";
    public long IncomeCents { get; set; }
    public long ExpenseCents { get; set; }
    
    public bool ShowIncome => CompanyType == CompanyType.IncomeOnly || CompanyType == CompanyType.Both;
    public bool ShowExpense => CompanyType == CompanyType.ExpenseOnly || CompanyType == CompanyType.Both;
}

public class CompanyTotalItem
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public CompanyType CompanyType { get; set; }
    public long TotalIncomeCents { get; set; }
    public long TotalExpenseCents { get; set; }
    public string TotalIncomeFormatted { get; set; } = "-";
    public string TotalExpenseFormatted { get; set; } = "-";
    public long NetCents => TotalIncomeCents - TotalExpenseCents;
    public string NetFormatted { get; set; } = "-";
    public bool IsNetNegative => NetCents < 0;
}
