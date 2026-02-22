using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace TeleCity.Infrastructure.Export;

public class PdfExportService : IPdfExportService
{
    private readonly IDailyRecordService _recordService;
    private readonly ILogger<PdfExportService> _logger;
    private static readonly CultureInfo De = new("de-DE");

    public PdfExportService(IDailyRecordService recordService, ILogger<PdfExportService> logger)
    {
        _recordService = recordService;
        _logger        = logger;

        // Set QuestPDF licence (Community licence is free for open source / small commercial)
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<string> ExportMonthlyAsync(int year, int month, string exportRootFolder)
    {
        var records = await _recordService.GetByMonthAsync(year, month);

        var outputDir = Path.Combine(exportRootFolder, "Exports", year.ToString(), month.ToString("D2"));
        Directory.CreateDirectory(outputDir);
        var filePath = Path.Combine(outputDir, $"TeleCity_{year}-{month:D2}.pdf");

        var monthName = new DateTime(year, month, 1).ToString("MMMM yyyy", De);

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(1.5f, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(8));

                page.Header().Column(col =>
                {
                    col.Item().Text($"TeleCity Dashboard – Monatsbericht {monthName}")
                        .FontSize(14).Bold().FontColor(QuestPDF.Infrastructure.Color.FromHex("#1A4B8C"));
                    col.Item().Text($"Erstellt: {DateTime.Now:dd.MM.yyyy HH:mm}")
                        .FontSize(9).FontColor(QuestPDF.Infrastructure.Color.FromHex("#666666"));
                    col.Item().LineHorizontal(1).LineColor(QuestPDF.Infrastructure.Color.FromHex("#1A4B8C"));
                });

                page.Content().PaddingTop(8).Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.ConstantColumn(60);  // Datum
                        cols.RelativeColumn(1);   // Decome +
                        cols.RelativeColumn(1);   // Decome -
                        cols.RelativeColumn(1);   // ATG +
                        cols.RelativeColumn(1);   // ATG -
                        cols.RelativeColumn(1);   // WU
                        cols.RelativeColumn(1);   // MG
                        cols.RelativeColumn(1);   // RIA
                        cols.RelativeColumn(1);   // Sonstige
                        cols.RelativeColumn(1);   // Telfaz
                        cols.RelativeColumn(1);   // Ausgaben
                        cols.RelativeColumn(1);   // Schulden
                        cols.RelativeColumn(2);   // Schuldner
                        cols.RelativeColumn(1);   // KAASE
                        cols.RelativeColumn(1);   // TOTAL
                    });

                    // Header row 1
                    HeaderCell(table, "Datum");
                    MergedHeader(table, "Decome", 2);
                    MergedHeader(table, "ATG", 2);
                    HeaderCell(table, "West.Union");
                    HeaderCell(table, "MoneyGram");
                    HeaderCell(table, "RIA");
                    HeaderCell(table, "Sonstige");
                    HeaderCell(table, "Telfaz");
                    HeaderCell(table, "Ausgaben");
                    HeaderCell(table, "Schulden");
                    HeaderCell(table, "Schuldner");
                    HeaderCell(table, "KAASE");
                    HeaderCell(table, "TOTAL");

                    // Header row 2
                    SubHeaderCell(table, "");
                    SubHeaderCell(table, "+"); SubHeaderCell(table, "-");
                    SubHeaderCell(table, "+"); SubHeaderCell(table, "-");
                    for (int i = 0; i < 9; i++) SubHeaderCell(table, "");

                    // Data rows
                    bool alt = false;
                    long[] colTotals = new long[15];

                    foreach (var rec in records)
                    {
                        var bg = alt
                            ? QuestPDF.Infrastructure.Color.FromHex("#F7F9FC")
                            : QuestPDF.Infrastructure.Color.FromHex("#FFFFFF");
                        alt = !alt;

                        var values = new long[]
                        {
                            0, // placeholder for date
                            rec.DemcomIncomeCents, rec.DemcomExpenseCents,
                            rec.ATGIncomeCents, rec.ATGExpenseCents,
                            rec.WesternUnionCents, rec.MoneyGramCents, rec.RIACents,
                            rec.SonstigeCents, rec.TelfazCents,
                            rec.AusgabenCents, rec.SchuldenCents,
                            0, // schuldner text
                            rec.KaaseCents, rec.TotalCents
                        };

                        DataCell(table, rec.Date.ToString("dd.MM.yy"), bg);
                        for (int i = 1; i < 15; i++)
                        {
                            if (i == 12)
                            {
                                DataCell(table, rec.SchuldnerInfo, bg);
                                continue;
                            }
                            var cents = values[i];
                            colTotals[i] += cents;
                            var colStr = FormatMoney(cents);
                            var isTotal = i == 14;
                            var color = isTotal
                                ? (cents >= 0 ? QuestPDF.Infrastructure.Color.FromHex("#1B5E20")
                                              : QuestPDF.Infrastructure.Color.FromHex("#B71C1C"))
                                : QuestPDF.Infrastructure.Color.FromHex("#212121");

                            table.Cell().Background(bg).Padding(2).AlignRight()
                                .Text(colStr).FontColor(color);
                        }
                    }

                    // Totals row
                    TotalCell(table, "GESAMT");
                    for (int i = 1; i < 15; i++)
                    {
                        if (i == 12) { TotalCell(table, ""); continue; }
                        var bg2 = QuestPDF.Infrastructure.Color.FromHex("#E3F2FD");
                        var cents = colTotals[i];
                        var color = cents >= 0
                            ? QuestPDF.Infrastructure.Color.FromHex("#1B5E20")
                            : QuestPDF.Infrastructure.Color.FromHex("#B71C1C");
                        table.Cell().Background(bg2).Padding(2).BorderTop(1).BorderColor(QuestPDF.Infrastructure.Color.FromHex("#1A4B8C"))
                            .AlignRight().Text(FormatMoney(cents)).Bold().FontColor(color);
                    }
                });

                page.Footer().AlignCenter()
                    .Text(x =>
                    {
                        x.Span("Seite ").FontSize(8);
                        x.CurrentPageNumber().FontSize(8);
                        x.Span(" / ").FontSize(8);
                        x.TotalPages().FontSize(8);
                    });
            });
        }).GeneratePdf(filePath);

        _logger.LogInformation("PDF exported to {Path}", filePath);
        return filePath;
    }

    // ── Table cell helpers ────────────────────────────────────────────────────

    private static void HeaderCell(TableDescriptor table, string text) =>
        table.Cell().Background(QuestPDF.Infrastructure.Color.FromHex("#1A4B8C"))
            .Padding(3).AlignCenter()
            .Text(text).Bold().FontColor(Colors.White).FontSize(7);

    private static void MergedHeader(TableDescriptor table, string text, int span) =>
        table.Cell().ColumnSpan((uint)span).Background(QuestPDF.Infrastructure.Color.FromHex("#1A4B8C"))
            .Padding(3).AlignCenter()
            .Text(text).Bold().FontColor(Colors.White).FontSize(7);

    private static void SubHeaderCell(TableDescriptor table, string text) =>
        table.Cell().Background(QuestPDF.Infrastructure.Color.FromHex("#2E5FA3"))
            .Padding(2).AlignCenter()
            .Text(text).Bold().FontColor(Colors.White).FontSize(7);

    private static void DataCell(TableDescriptor table, string text, QuestPDF.Infrastructure.Color bg) =>
        table.Cell().Background(bg).Padding(2).AlignLeft()
            .Text(text).FontSize(7);

    private static void TotalCell(TableDescriptor table, string text) =>
        table.Cell().Background(QuestPDF.Infrastructure.Color.FromHex("#E3F2FD"))
            .Padding(2).BorderTop(1).BorderColor(QuestPDF.Infrastructure.Color.FromHex("#1A4B8C"))
            .Text(text).Bold().FontSize(7);

    private static string FormatMoney(long cents)
    {
        if (cents == 0) return "-";
        var val = cents / 100m;
        return val < 0
            ? $"({Math.Abs(val).ToString("N2", De)} €)"
            : $"{val.ToString("N2", De)} €";
    }
}
