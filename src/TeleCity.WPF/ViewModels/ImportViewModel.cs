using ClosedXML.Excel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;
using TeleCity.WPF.Services;

namespace TeleCity.WPF.ViewModels;

// ─── Preview row model for Import screen ──────────────────────────────────────────────────

public class ImportPreviewRow
{
    private static readonly CultureInfo De = new("de-DE");
    private static string F(long c)
    {
        var v = c / 100m;
        return v < 0 ? $"({Math.Abs(v).ToString("N2", De)} €)" : $"{v.ToString("N2", De)} €";
    }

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
    public string Kaase        { get; }
    public string Total        { get; }

    public ImportPreviewRow(DailyRecord r)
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
        Kaase         = F(r.KaaseCents);
        Total         = F(r.TotalCents);
    }
}

// ─── ViewModel ────────────────────────────────────────────────────────────────

public partial class ImportViewModel : ObservableObject
{
    private readonly IDailyRecordService _recordService;
    private readonly IAuditService       _audit;
    private readonly SessionContext      _session;

    [ObservableProperty] private string  _filePath      = string.Empty;
    [ObservableProperty] private string  _statusMessage = string.Empty;
    [ObservableProperty] private bool    _canImport;
    [ObservableProperty] private bool    _hasPreview;
    [ObservableProperty] private string  _previewTitle  = string.Empty;
    [ObservableProperty] private bool    _isBusy;
    [ObservableProperty] private ObservableCollection<ImportPreviewRow> _previewRows = new();

    private List<DailyRecord> _parsed = new();

    public ImportViewModel(IDailyRecordService recordService, IAuditService audit, SessionContext session)
    {
        _recordService = recordService;
        _audit         = audit;
        _session       = session;
    }

    [RelayCommand]
    private void BrowseFile()
    {
        using var dlg = new System.Windows.Forms.OpenFileDialog
        {
            Title  = "Excel-Datei auswählen",
            Filter = "Excel-Dateien (*.xlsx;*.xlsm)|*.xlsx;*.xlsm|Alle Dateien (*.*)|*.*"
        };
        if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            FilePath = dlg.FileName;
    }

    [RelayCommand]
    private async Task PreviewAsync()
    {
        if (!File.Exists(FilePath)) { StatusMessage = "❌ Datei nicht gefunden."; return; }

        IsBusy = true;
        try
        {
            _parsed = await Task.Run(() => ParseExcelFile(FilePath));
            PreviewRows.Clear();
            foreach (var r in _parsed) PreviewRows.Add(new ImportPreviewRow(r));
            HasPreview    = PreviewRows.Count > 0;
            CanImport     = HasPreview;
            PreviewTitle  = $"Vorschau: {PreviewRows.Count} Einträge erkannt";
            StatusMessage = $"✅ {PreviewRows.Count} Einträge erkannt. Prüfen und dann 'Importieren' klicken.";
        }
        catch (Exception ex) { StatusMessage = $"❌ {ex.Message}"; CanImport = false; HasPreview = false; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ImportAsync()
    {
        if (_parsed.Count == 0) return;
        CanImport = false;
        IsBusy    = true;
        int ok = 0, fail = 0;

        foreach (var rec in _parsed)
        {
            try
            {
                await _recordService.SaveRecordAsync(rec, _session.CurrentUserId);
                ok++;
            }
            catch { fail++; }
        }

        await _audit.LogAsync(_session.CurrentUserId, _session.CurrentRole,
            AuditActionType.ImportData, "DailyRecord", null, null, null,
            new { Imported = ok, Failed = fail, Source = FilePath });

        StatusMessage = $"✅ Import abgeschlossen: {ok} importiert, {fail} fehlgeschlagen.";
        _parsed.Clear();
        PreviewRows.Clear();
        HasPreview = false;
        IsBusy     = false;

        // Record local change to prevent self-triggered refresh (multi-PC sync)
        App.MainWindowInstance?.RecordLocalChange();
    }

    // ── Excel parser ──────────────────────────────────────────────────────────

    private static List<DailyRecord> ParseExcelFile(string path)
    {
        using var wb = new XLWorkbook(path);

        // Find the main data sheet
        IXLWorksheet? ws = null;
        foreach (var sheet in wb.Worksheets)
        {
            if (sheet.Name.Contains("Master", StringComparison.OrdinalIgnoreCase) ||
                sheet.Name.Contains("Data",   StringComparison.OrdinalIgnoreCase))
            { ws = sheet; break; }
        }
        ws ??= wb.Worksheet(1);

        var records = new List<DailyRecord>();
        int lastRow = ws.LastRowUsed()?.RowNumber() ?? 3;

        for (int row = 3; row <= lastRow; row++)
        {
            var dateCell = ws.Cell(row, 1);
            if (dateCell.IsEmpty()) continue;

            DateTime date;
            if (dateCell.DataType == XLDataType.DateTime)
                date = dateCell.GetDateTime().Date;
            else if (DateTime.TryParseExact(dateCell.GetString(),
                new[] { "dd.MM.yyyy", "d.M.yyyy", "yyyy-MM-dd" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var pd))
                date = pd.Date;
            else continue;

            static long Cents(IXLWorksheet ws, int r, int col)
            {
                try
                {
                    var cell = ws.Cell(r, col);
                    return cell.IsEmpty() ? 0 : (long)Math.Round(cell.GetDouble() * 100);
                }
                catch { return 0; }
            }

            var rec = new DailyRecord
            {
                Date               = date,
                DemcomIncomeCents  = Cents(ws, row, 2),
                DemcomExpenseCents = Cents(ws, row, 3),
                ATGIncomeCents     = Cents(ws, row, 4),
                ATGExpenseCents    = Cents(ws, row, 5),
                WesternUnionCents  = Cents(ws, row, 6),
                MoneyGramCents     = Cents(ws, row, 7),
                RIACents           = Cents(ws, row, 8),
                SonstigeCents      = Cents(ws, row, 9),
                TelfazCents        = Cents(ws, row, 10),
                AusgabenCents      = Cents(ws, row, 11),
                SchuldenCents      = Cents(ws, row, 12),
                SchuldnerInfo      = ws.Cell(row, 13).GetString() ?? string.Empty,
                KaaseCents         = Cents(ws, row, 14),
                CreatedBy          = 0  // will be set by service
            };
            rec.ComputeTotal();
            records.Add(rec);
        }
        return records;
    }
}
