using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;
using TeleCity.WPF.Services;

namespace TeleCity.WPF.ViewModels;

public partial class QuickEntryViewModel : ObservableObject, IAsyncLoadable
{
    private readonly IDailyRecordService _recordService;
    private readonly IDebtService _debtService;
    private readonly ICompanyService _companyService;
    private readonly SessionContext _session;
    private static readonly CultureInfo De = new("de-DE");
    
    // Threshold for large value warning (100,000 EUR in cents)
    private const long LargeValueThreshold = 10000000; // 100,000.00 €

    [ObservableProperty] private DateTime _selectedDate = DateTime.Today;
    [ObservableProperty] private string _demcomIncome  = "0";
    [ObservableProperty] private string _demcomExpense = "0";
    [ObservableProperty] private string _atgIncome     = "0";
    [ObservableProperty] private string _atgExpense    = "0";
    [ObservableProperty] private string _westernUnion  = "0";
    [ObservableProperty] private string _moneyGram     = "0";
    [ObservableProperty] private string _ria           = "0";
    [ObservableProperty] private string _sonstige      = "0";
    [ObservableProperty] private string _telfaz        = "0";
    [ObservableProperty] private string _ausgaben      = "0";
    [ObservableProperty] private string _schulden      = "0";
    [ObservableProperty] private string _schuldnerInfo = string.Empty;
    [ObservableProperty] private string _ecPayments    = "0";
    [ObservableProperty] private string _kaase         = "0";
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private string _validationWarning = string.Empty;
    [ObservableProperty] private bool   _isBusy;
    [ObservableProperty] private bool   _isSuccess;
    [ObservableProperty] private bool   _isExistingRecord;
    [ObservableProperty] private string _saveButtonText = "💾  Speichern";
    [ObservableProperty] private bool   _hasBalanceError;

    // Dynamic company inputs
    [ObservableProperty] private ObservableCollection<CompanyInputItem> _companyInputs = new();

    // Debtor selection for debt integration - SELECT ONLY (creation in Debts section)
    [ObservableProperty] private ObservableCollection<DebtorItem> _debtors = new();
    [ObservableProperty] private DebtorItem? _selectedDebtor;
    [ObservableProperty] private string _debtorBalanceInfo = string.Empty;

    // Navigation action to go to Debts section
    public Action? NavigateToDebts { get; set; }

    // Legacy field mapping for backward compatibility with hardcoded fields
    private static readonly Dictionary<string, (string IncomeProp, string ExpenseProp)> LegacyFieldMapping = new()
    {
        ["Demcom"] = (nameof(DemcomIncome), nameof(DemcomExpense)),
        ["ATG"] = (nameof(AtgIncome), nameof(AtgExpense)),
        ["WesternUnion"] = (nameof(WesternUnion), nameof(WesternUnion)),
        ["MoneyGram"] = (nameof(MoneyGram), nameof(MoneyGram)),
        ["RIA"] = (nameof(Ria), nameof(Ria)),
        ["Sonstige"] = (nameof(Sonstige), nameof(Sonstige)),
        ["Telfaz"] = (nameof(Telfaz), nameof(Telfaz)),
    };

    // Whitelist of fields that should be included in TOTAL calculation
    // Excludes: SchuldnerInfo (text-only informational field)
    private static readonly string[] CalculableFields = new[]
    {
        nameof(DemcomIncome), nameof(DemcomExpense), nameof(AtgIncome), nameof(AtgExpense),
        nameof(WesternUnion), nameof(MoneyGram), nameof(Ria), nameof(Sonstige),
        nameof(Telfaz), nameof(Ausgaben), nameof(Schulden), nameof(EcPayments)
    };

    // Live preview total (computed from current field values)
    // Uses explicit whitelist - only calculable fields are included
    public long PreviewTotalCents
    {
        get
        {
            long di = ParseCents(DemcomIncome);
            long de = ParseCents(DemcomExpense);
            long ai = ParseCents(AtgIncome);
            long ae = ParseCents(AtgExpense);
            long wu = ParseCents(WesternUnion);
            long mg = ParseCents(MoneyGram);
            long ri = ParseCents(Ria);
            long so = ParseCents(Sonstige);
            long tf = ParseCents(Telfaz);
            long au = ParseCents(Ausgaben);
            long sc = ParseCents(Schulden);
            long ec = ParseCents(EcPayments);
            
            // Add dynamic company inputs to total
            long companyTotal = 0;
            foreach (var input in CompanyInputs)
            {
                companyTotal += input.IncomeCents - input.ExpenseCents;
            }
            
            // Formula: (Income - Expense) for each service + direct amounts - expenses + EC payments + dynamic companies
            return (di - de) + (ai - ae) + wu + mg + ri + so + tf - au - sc + ec + companyTotal;
        }
    }

    public string PreviewTotalFormatted
    {
        get
        {
            var cents = PreviewTotalCents;
            var v     = cents / 100m;
            return v < 0
                ? $"({Math.Abs(v).ToString("N2", De)} €)"
                : $"{v.ToString("N2", De)} €";
        }
    }

    // Live preview difference (KASSE - TOTAL)
    public long PreviewDifferenceCents
    {
        get
        {
            long kaase = ParseCents(Kaase);
            return kaase - PreviewTotalCents;
        }
    }

    public string PreviewDifferenceFormatted
    {
        get
        {
            var cents = PreviewDifferenceCents;
            var v     = cents / 100m;
            return v < 0
                ? $"({Math.Abs(v).ToString("N2", De)} €)"
                : $"{v.ToString("N2", De)} €";
        }
    }

    // Check if save is allowed - now allows saving even with balance difference (with warning)
    public bool CanSave => !IsBusy;

    public event Action? SaveSucceeded;

    public QuickEntryViewModel(IDailyRecordService recordService, IDebtService debtService, 
        ICompanyService companyService, SessionContext session)
    {
        _recordService = recordService;
        _debtService = debtService;
        _companyService = companyService;
        _session = session;
        
        PropertyChanged += (sender, args) =>
        {
            try
            {
                // Skip if this is the initial property set from ObservableProperty attribute
                if (args.PropertyName == nameof(PreviewTotalCents) || 
                    args.PropertyName == nameof(PreviewTotalFormatted) ||
                    args.PropertyName == nameof(PreviewDifferenceCents) ||
                    args.PropertyName == nameof(PreviewDifferenceFormatted) ||
                    args.PropertyName == nameof(CanSave) ||
                    args.PropertyName == nameof(ValidationWarning))
                    return;
                    
                OnPropertyChanged(nameof(PreviewTotalCents));
                OnPropertyChanged(nameof(PreviewTotalFormatted));
                OnPropertyChanged(nameof(PreviewDifferenceCents));
                OnPropertyChanged(nameof(PreviewDifferenceFormatted));
                
                // Check balance error
                var diff = PreviewDifferenceCents;
                HasBalanceError = diff != 0;
                OnPropertyChanged(nameof(CanSave));
                
                // Validate large values
                ValidateInput();
            }
            catch (Exception ex)
            {
                // Log error but don't crash
                System.Diagnostics.Debug.WriteLine($"PropertyChanged error: {ex.Message}");
            }
        };
    }

    private void ValidateInput()
    {
        var warnings = new List<string>();
        
        // Check each calculable field for large values
        var fields = new (string Name, string Value)[]
        {
            ("Demcom +", DemcomIncome), ("Demcom -", DemcomExpense),
            ("ATG +", AtgIncome), ("ATG -", AtgExpense),
            ("Western Union", WesternUnion), ("MoneyGram", MoneyGram),
            ("RIA", Ria), ("Sonstige", Sonstige), ("Telfaz", Telfaz),
            ("Ausgaben", Ausgaben), ("Schulden", Schulden), ("EC", EcPayments),
            ("Kasse", Kaase)
        };
        
        foreach (var (name, value) in fields)
        {
            var cents = ParseCents(value);
            if (Math.Abs(cents) > LargeValueThreshold)
            {
                warnings.Add($"⚠️ {name}: Mögliche falsche Eingabe (sehr hoher Wert)");
            }
        }
        
        ValidationWarning = warnings.Count > 0 ? string.Join(" | ", warnings) : string.Empty;
    }

    public async Task LoadAsync()
    {
        await LoadCompaniesAsync();
        await LoadDebtorsAsync();
        await LoadForDateAsync(SelectedDate);
    }

    private async Task LoadCompaniesAsync()
    {
        try
        {
            var companies = await _companyService.GetActiveCompaniesAsync();
            CompanyInputs.Clear();
            
            foreach (var company in companies)
            {
                var input = new CompanyInputItem(company);
                
                // Subscribe to property changes for dynamic total calculation
                input.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == nameof(CompanyInputItem.IncomeCents) || 
                        e.PropertyName == nameof(CompanyInputItem.ExpenseCents))
                    {
                        OnPropertyChanged(nameof(PreviewTotalCents));
                        OnPropertyChanged(nameof(PreviewTotalFormatted));
                        OnPropertyChanged(nameof(PreviewDifferenceCents));
                        OnPropertyChanged(nameof(PreviewDifferenceFormatted));
                    }
                };
                
                CompanyInputs.Add(input);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading companies: {ex.Message}");
        }
    }

    private async Task LoadDebtorsAsync()
    {
        try
        {
            var all = await _debtService.GetAllDebtorsAsync();
            Debtors.Clear();
            foreach (var d in all)
            {
                // Skip debtors without valid account data to avoid null reference errors
                if (d?.Account == null) continue;
                Debtors.Add(new DebtorItem(d));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading debtors: {ex.Message}");
        }
    }

    partial void OnSelectedDebtorChanged(DebtorItem? value)
    {
        if (value != null)
        {
            DebtorBalanceInfo = $"Aktueller Saldo: {value.Balance}";
        }
        else
        {
            DebtorBalanceInfo = string.Empty;
        }
    }

    partial void OnSelectedDateChanged(DateTime value) =>
        _ = LoadForDateAsync(value);

    private async Task LoadForDateAsync(DateTime date)
    {
        var existing = await _recordService.GetByDateAsync(date);
        if (existing != null)
        {
            IsExistingRecord = true;
            SaveButtonText   = "💾  Aktualisieren";
            PopulateFromRecord(existing);
        }
        else
        {
            IsExistingRecord = false;
            SaveButtonText   = "💾  Speichern";
            ClearFields();
        }
        StatusMessage = string.Empty;
        ValidationWarning = string.Empty;
        HasBalanceError = false;
        OnPropertyChanged(nameof(CanSave));
    }

    // Navigate to Debts section to create new debtor
    [RelayCommand]
    private void NavigateToDebtsSection()
    {
        NavigateToDebts?.Invoke();
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        if (App.Session.DatabaseCorrupted)
        {
            StatusMessage = "❌ Schreibzugriff gesperrt (DB-Korruption). Bitte Backup wiederherstellen.";
            return;
        }

        IsBusy = true;
        IsSuccess = false;
        StatusMessage = "Speichert…";

        try
        {
            var record = BuildRecord();
            await _recordService.SaveRecordAsync(record, _session.CurrentUserId);

            // Handle debt integration - create debt record if Schulden > 0 and debtor is selected
            var schuldenCents = ParseCents(Schulden);
            string debtMessage = string.Empty;
            
            if (schuldenCents > 0)
            {
                debtMessage = await CreateDebtRecordAsync(schuldenCents);
            }

            IsSuccess     = true;
            
            // Combine messages - show debt message if present, otherwise show success
            if (!string.IsNullOrEmpty(debtMessage))
            {
                StatusMessage = $"✅ Gespeichert • {debtMessage}";
            }
            else
            {
                StatusMessage = $"✅ Gespeichert um {DateTime.Now:HH:mm:ss}";
            }
            
            IsExistingRecord = true;
            SaveButtonText   = "💾  Aktualisieren";
            SaveSucceeded?.Invoke();

            // Record local change to prevent self-triggered refresh (multi-PC sync)
            App.MainWindowInstance?.RecordLocalChange();
        }
        catch (TimeoutException)
        {
            StatusMessage = "❌ Datenbanksperre: Anderer PC schreibt gerade. Bitte kurz warten und erneut versuchen.";
        }
        catch (Exception ex)
        {
            var err = $"ERR: {ex.Message}";
            if (ex.InnerException != null) err += $" | Inner: {ex.InnerException.Message}";
            System.Diagnostics.Debug.WriteLine(err);
            try { var p = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TeleCityDashboard", "err.txt"); System.IO.File.AppendAllText(p, $"\n{DateTime.Now:HH:mm:ss} {err}"); } catch {}
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(CanSave));
        }
    }

    private async Task<string> CreateDebtRecordAsync(long amountCents)
    {
        // Must have a selected debtor to create debt record
        if (SelectedDebtor == null)
        {
            return "⚠️ Kein Schuldner ausgewählt";
        }

        // Save the debtor info BEFORE any operations that might clear state
        var debtorId = SelectedDebtor.DebtorId;
        var debtorName = SelectedDebtor.Name;

        try
        {
            // Issue the debt for selected debtor
            await _debtService.IssueDebtAsync(
                debtorId,
                SelectedDate,
                amountCents,
                $"Schnelleingabe vom {DateTime.Now:dd.MM.yyyy}",
                _session.CurrentUserId);

            // Refresh debtor list to show updated balance
            await LoadDebtorsAsync();
            
            // Clear selected debtor after successful save for next entry
            SelectedDebtor = null;
            
            return $"Schulden: {amountCents / 100m:N2} € für {debtorName}";
        }
        catch (Exception ex)
        {
            // Log full exception details
            System.Diagnostics.Debug.WriteLine($"Error creating debt record: {ex}");
            System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
            return $"⚠️ Schulden-Fehler: {ex.Message}";
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private DailyRecord BuildRecord()
    {
        var record = new DailyRecord
        {
            Date               = SelectedDate.Date,
            DemcomIncomeCents  = ParseCents(DemcomIncome),
            DemcomExpenseCents = ParseCents(DemcomExpense),
            ATGIncomeCents     = ParseCents(AtgIncome),
            ATGExpenseCents    = ParseCents(AtgExpense),
            WesternUnionCents  = ParseCents(WesternUnion),
            MoneyGramCents     = ParseCents(MoneyGram),
            RIACents           = ParseCents(Ria),
            SonstigeCents      = ParseCents(Sonstige),
            TelfazCents        = ParseCents(Telfaz),
            AusgabenCents      = ParseCents(Ausgaben),
            SchuldenCents      = ParseCents(Schulden),
            SchuldnerInfo      = SchuldnerInfo.Trim(),
            EcPaymentsCents    = ParseCents(EcPayments),
            KaaseCents         = ParseCents(Kaase)
        };
        
        // Add dynamic company balances
        foreach (var input in CompanyInputs)
        {
            if (input.IncomeCents != 0 || input.ExpenseCents != 0)
            {
                record.CompanyBalances.Add(new DailyRecordCompanyBalance
                {
                    CompanyId = input.CompanyId,
                    IncomeCents = input.IncomeCents,
                    ExpenseCents = input.ExpenseCents
                });
            }
        }
        
        // Compute and save TOTAL and Difference
        record.ComputeTotal();
        record.ComputeDifference();
        return record;
    }

    private void PopulateFromRecord(DailyRecord r)
    {
        DemcomIncome  = FormatEuro(r.DemcomIncomeCents);
        DemcomExpense = FormatEuro(r.DemcomExpenseCents);
        AtgIncome     = FormatEuro(r.ATGIncomeCents);
        AtgExpense    = FormatEuro(r.ATGExpenseCents);
        WesternUnion  = FormatEuro(r.WesternUnionCents);
        MoneyGram     = FormatEuro(r.MoneyGramCents);
        Ria           = FormatEuro(r.RIACents);
        Sonstige      = FormatEuro(r.SonstigeCents);
        Telfaz        = FormatEuro(r.TelfazCents);
        Ausgaben      = FormatEuro(r.AusgabenCents);
        Schulden      = FormatEuro(r.SchuldenCents);
        SchuldnerInfo = r.SchuldnerInfo;
        EcPayments    = FormatEuro(r.EcPaymentsCents);
        Kaase         = FormatEuro(r.KaaseCents);
        
        // Populate dynamic company inputs from record
        if (r.CompanyBalances != null && r.CompanyBalances.Any())
        {
            foreach (var balance in r.CompanyBalances)
            {
                var input = CompanyInputs.FirstOrDefault(c => c.CompanyId == balance.CompanyId);
                if (input != null)
                {
                    input.IncomeCents = balance.IncomeCents;
                    input.ExpenseCents = balance.ExpenseCents;
                }
            }
        }
        
        // Validate loaded values
        ValidateInput();
        
        // Check balance
        HasBalanceError = r.DifferenceCents != 0;
        OnPropertyChanged(nameof(CanSave));
    }

    private void ClearFields()
    {
        DemcomIncome = DemcomExpense = AtgIncome = AtgExpense =
        WesternUnion = MoneyGram = Ria = Sonstige = Telfaz =
        Ausgaben = Schulden = EcPayments = Kaase = "0";
        SchuldnerInfo = string.Empty;
        
        // Clear dynamic company inputs
        foreach (var input in CompanyInputs)
        {
            input.IncomeCents = 0;
            input.ExpenseCents = 0;
        }
    }

    private static long ParseCents(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return 0;
        
        try
        {
            // Trim spaces and handle leading zeros
            var normalised = input.Trim();
            
            // Accept both 1234.56 and 1234,56
            normalised = normalised.Replace(",", ".");
            
            // Handle multiple decimal separators or invalid input
            // If the input has multiple dots, take only the first valid number
            var dotCount = normalised.Count(c => c == '.');
            if (dotCount > 1)
            {
                // Try to find the correct decimal position
                var lastDot = normalised.LastIndexOf('.');
                var before = normalised.Substring(0, lastDot).Replace(".", "");
                var after = normalised.Substring(lastDot + 1);
                normalised = before + "." + after;
            }
            
            if (decimal.TryParse(normalised, NumberStyles.Any, CultureInfo.InvariantCulture, out var dec))
                return (long)Math.Round(dec * 100);
            return 0;
        }
        catch
        {
            // If parsing fails, return 0 instead of crashing
            return 0;
        }
    }

    private static string FormatEuro(long cents) =>
        (cents / 100m).ToString("N2", De);
}

/// <summary>
/// Represents a dynamic company input field in Quick Entry
/// </summary>
public partial class CompanyInputItem : ObservableObject
{
    public int CompanyId { get; }
    public string CompanyName { get; }
    public string DisplayName { get; }
    public CompanyType CompanyType { get; }
    
    // Show income field for IncomeOnly and Both types
    [ObservableProperty] private long _incomeCents;
    
    // Show expense field for ExpenseOnly and Both types
    [ObservableProperty] private long _expenseCents;
    
    public bool ShowIncome => CompanyType == CompanyType.IncomeOnly || CompanyType == CompanyType.Both;
    public bool ShowExpense => CompanyType == CompanyType.ExpenseOnly || CompanyType == CompanyType.Both;
    
    public string IncomeLabel => CompanyType == CompanyType.IncomeOnly ? "+" : "Einnahmen";
    public string ExpenseLabel => CompanyType == CompanyType.ExpenseOnly ? "-" : "Ausgaben";
    
    public CompanyInputItem(Company company)
    {
        CompanyId = company.CompanyId;
        CompanyName = company.Name;
        DisplayName = company.DisplayName;
        CompanyType = company.Type;
    }
}
