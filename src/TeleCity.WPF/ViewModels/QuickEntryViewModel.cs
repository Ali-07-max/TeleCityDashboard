using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Globalization;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.WPF.Services;

namespace TeleCity.WPF.ViewModels;

public partial class QuickEntryViewModel : ObservableObject, IAsyncLoadable
{
    private readonly IDailyRecordService _recordService;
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
            
            // Formula: (Income - Expense) for each service + direct amounts - expenses + EC payments
            return (di - de) + (ai - ae) + wu + mg + ri + so + tf - au - sc + ec;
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

    public QuickEntryViewModel(IDailyRecordService recordService, SessionContext session)
    {
        _recordService = recordService;
        _session       = session;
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
        await LoadForDateAsync(SelectedDate);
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

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        if (App.Session.DatabaseCorrupted)
        {
            StatusMessage = "❌ Schreibzugriff gesperrt (DB-Korruption). Bitte Backup wiederherstellen.";
            return;
        }

        // No balance check - allow saving even with balance difference
        // (balance check removed to fix save issues)

        IsBusy = true;
        IsSuccess = false;
        StatusMessage = "Speichert…";

        try
        {
            var record = BuildRecord();
            await _recordService.SaveRecordAsync(record, _session.CurrentUserId);

            IsSuccess     = true;
            StatusMessage = $"✅ Gespeichert um {DateTime.Now:HH:mm:ss}";
            IsExistingRecord = true;
            SaveButtonText   = "💾  Aktualisieren";
            SaveSucceeded?.Invoke();
        }
        catch (TimeoutException)
        {
            StatusMessage = "❌ Datenbanksperre: Anderer PC schreibt gerade. Bitte kurz warten und erneut versuchen.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"❌ Fehler: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(CanSave));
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
