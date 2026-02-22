namespace TeleCity.Application.DTOs;

public record MonthSummaryDto(
    int Year,
    int Month,
    long TotalDemcomNetCents,
    long TotalATGNetCents,
    long TotalWesternUnionCents,
    long TotalMoneyGramCents,
    long TotalRIACents,
    long TotalSonstigeCents,
    long TotalTelfazCents,
    long TotalAusgabenCents,
    long TotalSchuldenCents,
    long TotalEcPaymentsCents,
    long GrandTotalCents,
    int RecordCount);

public record LoginResultDto(bool Success, string? ErrorMessage, Domain.Entities.User? User);
