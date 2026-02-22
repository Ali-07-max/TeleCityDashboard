using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Globalization;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.WPF.Services;

namespace TeleCity.WPF.ViewModels;

public partial class DashboardViewModel : ObservableObject, IAsyncLoadable
{
    private readonly IDailyRecordService _recordService;
    private readonly IDebtService _debtService;
    private readonly IExcelExportService _excel;
    private readonly IPdfExportService   _pdf;
    private readonly SessionContext _session;
    private static readonly CultureInfo De = new("de-DE");

    [ObservableProperty] private string _welcomeText     = string.Empty;
    [ObservableProperty] private string _todayTotal      = "–";
    [ObservableProperty] private string _todaySchulden   = "–";
    [ObservableProperty] private string _todayIssuedDebt = "–";
    [ObservableProperty] private string _todayRepaidDebt = "–";
    [ObservableProperty] private string _monthTotal      = "–";
    [ObservableProperty] private string _monthRecordCount = "–";
    [ObservableProperty] private string _totalDebts      = "–";
    [ObservableProperty] private int    _debtorCount    = 0;
    [ObservableProperty] private string _exportStatus    = string.Empty;
    [ObservableProperty] private bool   _isBusy;

    public DashboardViewModel(
        IDailyRecordService recordService,
        IDebtService debtService,
        IExcelExportService excelExport,
        IPdfExportService   pdfExport,
        SessionContext session)
    {
        _recordService = recordService;
        _debtService = debtService;
        _excel         = excelExport;
        _pdf           = pdfExport;
        _session       = session;
    }

    public async Task LoadAsync()
    {
        await RefreshAllAsync();
    }

    /// <summary>
    /// Public method to refresh dashboard data - can be called externally when navigating back to dashboard
    /// </summary>
    public async Task RefreshAllAsync()
    {
        var user = _session.CurrentUser;
        WelcomeText = $"Willkommen, {user?.Username} ({(user?.Role.ToString() == "Owner" ? "Inhaber" : "Mitarbeiter")})";

        var today  = await _recordService.GetByDateAsync(DateTime.Today);
        TodayTotal = today != null
            ? FormatMoney(today.TotalCents)
            : "Kein Eintrag heute";

        // Load today's Schulden (debt amount entered in Quick Entry)
        TodaySchulden = today != null && today.SchuldenCents > 0
            ? FormatMoney(today.SchuldenCents)
            : "–";

        // Load today's debt activity from Debt Management system
        await LoadTodayDebtActivityAsync();

        var month = await _recordService.GetByMonthAsync(DateTime.Today.Year, DateTime.Today.Month);
        var monthSum = month.Sum(r => r.TotalCents);
        MonthTotal       = FormatMoney(monthSum);
        MonthRecordCount = $"{month.Count} Einträge";

        // Load total debts from debt management system
        await LoadTotalDebtsAsync();
    }

    private async Task LoadTotalDebtsAsync()
    {
        try
        {
            var debtors = await _debtService.GetAllDebtorsAsync();
            DebtorCount = debtors.Count;
            
            long totalDebts = 0;
            foreach (var debtor in debtors)
            {
                totalDebts += await _debtService.GetOutstandingBalanceAsync(debtor.DebtorId);
            }
            TotalDebts = FormatMoney(totalDebts);
        }
        catch (Exception ex)
        {
            TotalDebts = "Fehler";
            System.Diagnostics.Debug.WriteLine($"Error loading total debts: {ex.Message}");
        }
    }

    private async Task LoadTodayDebtActivityAsync()
    {
        try
        {
            var today = DateTime.Today;
            var issued = await _debtService.GetTotalIssuedForDateAsync(today);
            var repaid = await _debtService.GetTotalRepaidForDateAsync(today);
            
            TodayIssuedDebt = issued > 0 ? FormatMoney(issued) : "–";
            TodayRepaidDebt = repaid > 0 ? FormatMoney(repaid) : "–";
        }
        catch (Exception ex)
        {
            TodayIssuedDebt = "Fehler";
            TodayRepaidDebt = "Fehler";
            System.Diagnostics.Debug.WriteLine($"Error loading today's debt activity: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task ExportExcelAsync()
    {
        if (string.IsNullOrWhiteSpace(_session.BackupFolder))
        {
            ExportStatus = "❌ OneDrive-Ordner nicht konfiguriert.";
            return;
        }
        IsBusy = true;
        ExportStatus = "Exportiere Excel…";
        try
        {
            var path = await _excel.ExportMonthlyAsync(
                DateTime.Today.Year, DateTime.Today.Month, _session.BackupFolder);
            ExportStatus = $"✅ Excel gespeichert: {path}";
        }
        catch (Exception ex) { ExportStatus = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ExportPdfAsync()
    {
        if (string.IsNullOrWhiteSpace(_session.BackupFolder))
        {
            ExportStatus = "❌ OneDrive-Ordner nicht konfiguriert.";
            return;
        }
        IsBusy = true;
        ExportStatus = "Exportiere PDF…";
        try
        {
            var path = await _pdf.ExportMonthlyAsync(
                DateTime.Today.Year, DateTime.Today.Month, _session.BackupFolder);
            ExportStatus = $"✅ PDF gespeichert: {path}";
        }
        catch (Exception ex) { ExportStatus = $"❌ {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private static string FormatMoney(long cents)
    {
        var v = cents / 100m;
        return v < 0
            ? $"({Math.Abs(v).ToString("N2", De)} €)"
            : $"{v.ToString("N2", De)} €";
    }
}
