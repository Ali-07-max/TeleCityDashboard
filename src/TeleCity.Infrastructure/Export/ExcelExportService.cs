using ClosedXML.Excel;
using Microsoft.Extensions.Logging;
using System.Globalization;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;

namespace TeleCity.Infrastructure.Export;

public class ExcelExportService : IExcelExportService
{
    private readonly IDailyRecordService _recordService;
    private readonly ICompanyService _companyService;
    private readonly ILogger<ExcelExportService> _logger;
    private static readonly CultureInfo De = new("de-DE");

    public ExcelExportService(IDailyRecordService recordService, ICompanyService companyService, ILogger<ExcelExportService> logger)
    {
        _recordService = recordService;
        _companyService = companyService;
        _logger        = logger;
    }

    public async Task<string> ExportMonthlyAsync(int year, int month, string exportRootFolder)
    {
        var records = await _recordService.GetByMonthAsync(year, month);
        var recordByDay = records.ToDictionary(r => r.Date.Day);
        
        // Get active companies for dynamic columns
        var companies = (await _companyService.GetActiveCompaniesAsync())
            .OrderBy(c => c.DisplayOrder)
            .ToList();

        var outputDir = Path.Combine(exportRootFolder, "Exports", year.ToString(), month.ToString("D2"));
        Directory.CreateDirectory(outputDir);
        var filePath = Path.Combine(outputDir, $"TeleCity_{year}-{month:D2}.xlsx");

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add($"{year}-{month:D2}");

        // Calculate column layout
        // Fixed columns: Date(A), then legacy fields (B-O), then dynamic companies
        // Legacy: Demcom+/-(B-C), ATG+/-(D-E), WesternUnion(F), MoneyGram(G), RIA(H), Sonstige(I), Telfaz(J), Ausgaben(K), Schulden(L), SchuldnerInfo(M), KAASE(N), TOTAL(O)
        // That's columns 1-15 (A-O)
        // Dynamic companies start from column 16 (P)
        
        int firstDynamicCol = 16;
        
        // ── Row 1: Grouped headers ──────────────────────────────────────────
        ws.Cell("A1").Value = "Datum";
        ws.Range("B1:C1").Merge().Value = "Demcom";
        ws.Range("D1:E1").Merge().Value = "ATG";
        ws.Cell("F1").Value = "Western Union";
        ws.Cell("G1").Value = "MoneyGram";
        ws.Cell("H1").Value = "RIA";
        ws.Cell("I1").Value = "Sonstige";
        ws.Cell("J1").Value = "Telfaz";
        ws.Cell("K1").Value = "Ausgaben";
        ws.Cell("L1").Value = "Schulden";
        ws.Cell("M1").Value = "Schuldner & Info";
        ws.Cell("N1").Value = "KAASE";
        ws.Cell("O1").Value = "TOTAL";
        
        // Dynamic company headers
        int colIdx = firstDynamicCol;
        foreach (var company in companies)
        {
            var colLetter = ColumnLetter(colIdx);
            if (company.Type == CompanyType.Both)
            {
                // Two columns: + and -
                ws.Range(colLetter + "1:" + ColumnLetter(colIdx + 1) + "1").Merge().Value = company.DisplayName;
                colIdx += 2;
            }
            else if (company.Type == CompanyType.IncomeOnly)
            {
                ws.Cell(colLetter + "1").Value = company.DisplayName + " +";
                colIdx++;
            }
            else if (company.Type == CompanyType.ExpenseOnly)
            {
                ws.Cell(colLetter + "1").Value = company.DisplayName + " -";
                colIdx++;
            }
            else // Other
            {
                ws.Cell(colLetter + "1").Value = company.DisplayName;
                colIdx++;
            }
        }
        
        int totalCols = colIdx - 1;

        StyleHeaderRow1(ws, totalCols);

        // ── Row 2: Sub-headers ─────────────────────────────────────────────
        ws.Cell("A2").Value = "";
        ws.Cell("B2").Value = "+";
        ws.Cell("C2").Value = "-";
        ws.Cell("D2").Value = "+";
        ws.Cell("E2").Value = "-";
        ws.Cell("F2").Value = "";
        ws.Cell("G2").Value = "";
        ws.Cell("H2").Value = "";
        ws.Cell("I2").Value = "";
        ws.Cell("J2").Value = "";
        ws.Cell("K2").Value = "";
        ws.Cell("L2").Value = "";
        ws.Cell("M2").Value = "";
        ws.Cell("N2").Value = "";
        ws.Cell("O2").Value = "";
        
        // Dynamic company sub-headers
        colIdx = firstDynamicCol;
        foreach (var company in companies)
        {
            var colLetter = ColumnLetter(colIdx);
            if (company.Type == CompanyType.Both)
            {
                ws.Cell(colLetter + "2").Value = "+";
                ws.Cell(ColumnLetter(colIdx + 1) + "2").Value = "-";
                colIdx += 2;
            }
            else if (company.Type == CompanyType.IncomeOnly)
            {
                ws.Cell(colLetter + "2").Value = "+";
                colIdx++;
            }
            else if (company.Type == CompanyType.ExpenseOnly)
            {
                ws.Cell(colLetter + "2").Value = "-";
                colIdx++;
            }
            else
            {
                ws.Cell(colLetter + "2").Value = "";
                colIdx++;
            }
        }
        
        StyleHeaderRow2(ws, totalCols);

        // Freeze rows 1-2
        ws.SheetView.FreezeRows(2);

        // ── Data rows ──────────────────────────────────────────────────────
        int daysInMonth = DateTime.DaysInMonth(year, month);
        int dataRow = 3;

        for (int day = 1; day <= daysInMonth; day++)
        {
            recordByDay.TryGetValue(day, out var rec);
            if (rec == null) continue; // skip empty days

            var date = new DateTime(year, month, day);
            WriteDataRow(ws, dataRow, date, rec, companies, firstDynamicCol);
            dataRow++;
        }

        // ── Totals row ─────────────────────────────────────────────────────
        if (dataRow > 3)
        {
            WriteTotalsRow(ws, dataRow, 3, dataRow - 1, companies, firstDynamicCol);
        }

        // ── Column widths ──────────────────────────────────────────────────
        ws.Column("A").Width = 14;
        foreach (var col in new[] { "B","C","D","E","F","G","H","I","J","K","L","N","O" })
            ws.Column(col).Width = 16;
        ws.Column("M").Width = 30;
        
        // Dynamic company column widths
        colIdx = firstDynamicCol;
        foreach (var company in companies)
        {
            ws.Column(ColumnLetter(colIdx)).Width = 14;
            if (company.Type == CompanyType.Both)
            {
                ws.Column(ColumnLetter(colIdx + 1)).Width = 14;
                colIdx += 2;
            }
            else
            {
                colIdx++;
            }
        }

        // ── Conditional formatting on TOTAL column ─────────────────────────
        if (dataRow > 3)
        {
            var totalRange = ws.Range($"O3:O{dataRow - 1}");
            totalRange.AddConditionalFormat()
                .WhenGreaterThan(0)
                .Fill.SetBackgroundColor(XLColor.LightGreen);
            totalRange.AddConditionalFormat()
                .WhenLessThan(0)
                .Fill.SetBackgroundColor(XLColor.LightCoral);
        }

        wb.SaveAs(filePath);
        _logger.LogInformation("Excel exported to {Path}", filePath);
        return filePath;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static void WriteDataRow(IXLWorksheet ws, int row, DateTime date, DailyRecord rec, List<Company> companies, int firstDynamicCol)
    {
        ws.Cell(row, 1).Value = date.ToString("dd.MM.yyyy");

        SetMoney(ws.Cell(row, 2), rec.DemcomIncomeCents);
        SetMoney(ws.Cell(row, 3), rec.DemcomExpenseCents);
        SetMoney(ws.Cell(row, 4), rec.ATGIncomeCents);
        SetMoney(ws.Cell(row, 5), rec.ATGExpenseCents);
        SetMoney(ws.Cell(row, 6), rec.WesternUnionCents);
        SetMoney(ws.Cell(row, 7), rec.MoneyGramCents);
        SetMoney(ws.Cell(row, 8), rec.RIACents);
        SetMoney(ws.Cell(row, 9), rec.SonstigeCents);
        SetMoney(ws.Cell(row, 10), rec.TelfazCents);
        SetMoney(ws.Cell(row, 11), rec.AusgabenCents);
        SetMoney(ws.Cell(row, 12), rec.SchuldenCents);
        ws.Cell(row, 13).Value = rec.SchuldnerInfo;
        SetMoney(ws.Cell(row, 14), rec.KaaseCents);
        SetMoney(ws.Cell(row, 15), rec.TotalCents);

        // Dynamic company columns
        int colIdx = firstDynamicCol;
        foreach (var company in companies)
        {
            var balance = rec.CompanyBalances?.FirstOrDefault(b => b.CompanyId == company.CompanyId);
            
            if (company.Type == CompanyType.Both)
            {
                SetMoney(ws.Cell(row, colIdx), balance?.IncomeCents ?? 0);
                SetMoney(ws.Cell(row, colIdx + 1), balance?.ExpenseCents ?? 0);
                colIdx += 2;
            }
            else if (company.Type == CompanyType.IncomeOnly)
            {
                SetMoney(ws.Cell(row, colIdx), balance?.IncomeCents ?? 0);
                colIdx++;
            }
            else if (company.Type == CompanyType.ExpenseOnly)
            {
                SetMoney(ws.Cell(row, colIdx), balance?.ExpenseCents ?? 0);
                colIdx++;
            }
            else // Other
            {
                // For "Other" type, show net (Income - Expense)
                long net = (balance?.IncomeCents ?? 0) - (balance?.ExpenseCents ?? 0);
                SetMoney(ws.Cell(row, colIdx), net);
                colIdx++;
            }
        }

        // Alternate row shading
        int totalCols = colIdx - 1;
        if (row % 2 == 0)
            ws.Range(row, 1, row, totalCols).Style.Fill.BackgroundColor = XLColor.FromHtml("#F7F9FC");
    }

    private static void SetMoney(IXLCell cell, long cents)
    {
        var value = cents / 100m;
        cell.Value = value;
        // Format: #,##0.00 € — negative in parentheses
        cell.Style.NumberFormat.Format = @"#,##0.00 ""€"";(#,##0.00 ""€"")";
    }

    private static void WriteTotalsRow(IXLWorksheet ws, int row, int firstData, int lastData, List<Company> companies, int firstDynamicCol)
    {
        ws.Cell(row, 1).Value = "GESAMT";
        ws.Cell(row, 1).Style.Font.Bold = true;

        // Legacy columns (2-15), skip 13 (SchuldnerInfo)
        for (int col = 2; col <= 15; col++)
        {
            if (col == 13) continue; // Skip Schuldner & Info text column

            var colLetter = ColumnLetter(col);
            ws.Cell(row, col).FormulaA1 = $"=SUM({colLetter}{firstData}:{colLetter}{lastData})";
            ws.Cell(row, col).Style.Font.Bold = true;
            ws.Cell(row, col).Style.Fill.BackgroundColor = XLColor.FromHtml("#E3F2FD");
            ws.Cell(row, col).Style.NumberFormat.Format = @"#,##0.00 ""€"";(#,##0.00 ""€"")";
        }

        // Dynamic company columns
        int colIdx = firstDynamicCol;
        foreach (var company in companies)
        {
            var colLetter = ColumnLetter(colIdx);
            ws.Cell(row, colIdx).FormulaA1 = $"=SUM({colLetter}{firstData}:{colLetter}{lastData})";
            ws.Cell(row, colIdx).Style.Font.Bold = true;
            ws.Cell(row, colIdx).Style.Fill.BackgroundColor = XLColor.FromHtml("#E3F2FD");
            ws.Cell(row, colIdx).Style.NumberFormat.Format = @"#,##0.00 ""€"";(#,##0.00 ""€"")";
            
            if (company.Type == CompanyType.Both)
            {
                colIdx++;
                colLetter = ColumnLetter(colIdx);
                ws.Cell(row, colIdx).FormulaA1 = $"=SUM({colLetter}{firstData}:{colLetter}{lastData})";
                ws.Cell(row, colIdx).Style.Font.Bold = true;
                ws.Cell(row, colIdx).Style.Fill.BackgroundColor = XLColor.FromHtml("#E3F2FD");
                ws.Cell(row, colIdx).Style.NumberFormat.Format = @"#,##0.00 ""€"";(#,##0.00 ""€"")";
                colIdx++;
            }
            else
            {
                colIdx++;
            }
        }

        ws.Row(row).Style.Border.TopBorder = XLBorderStyleValues.Double;
    }

    private static void StyleHeaderRow1(IXLWorksheet ws, int totalCols)
    {
        var range = ws.Range(1, 1, 1, totalCols);
        range.Style.Font.Bold            = true;
        range.Style.Fill.BackgroundColor = XLColor.FromHtml("#1A4B8C");
        range.Style.Font.FontColor       = XLColor.White;
        range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        range.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
    }

    private static void StyleHeaderRow2(IXLWorksheet ws, int totalCols)
    {
        var range = ws.Range(1, 2, totalCols, 2);
        range.Style.Font.Bold            = true;
        range.Style.Fill.BackgroundColor = XLColor.FromHtml("#2E5FA3");
        range.Style.Font.FontColor       = XLColor.White;
        range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static string ColumnLetter(int col)
    {
        col--; // 0-indexed
        string result = "";
        while (col >= 0)
        {
            result = (char)('A' + col % 26) + result;
            col = col / 26 - 1;
        }
        return result;
    }
}
