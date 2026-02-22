using FluentAssertions;
using TeleCity.Domain.Entities;
using Xunit;

namespace TeleCity.Tests.Domain;

/// <summary>Tests for DailyRecord.ComputeTotal()
/// Formula: (DemcomIn - DemcomOut) + (ATGIn - ATGOut)
///        + WU + MG + RIA + Sonstige + Telfaz
///        - Ausgaben - Schulden + EcPayments
/// KaaseCents is NOT included in Total.
/// </summary>
public class DailyRecordTotalsTests
{
    private static DailyRecord Make(
        long demIn = 0, long demOut = 0,
        long atgIn = 0, long atgOut = 0,
        long wu    = 0, long mg     = 0, long ria = 0,
        long sons  = 0, long telfaz = 0,
        long aus   = 0, long sch    = 0, long ec = 0,
        long kaase = 0)
    {
        var r = new DailyRecord
        {
            DemcomIncomeCents  = demIn,
            DemcomExpenseCents = demOut,
            ATGIncomeCents     = atgIn,
            ATGExpenseCents    = atgOut,
            WesternUnionCents  = wu,
            MoneyGramCents     = mg,
            RIACents           = ria,
            SonstigeCents      = sons,
            TelfazCents        = telfaz,
            AusgabenCents      = aus,
            SchuldenCents      = sch,
            EcPaymentsCents    = ec,
            KaaseCents         = kaase
        };
        r.ComputeTotal();
        return r;
    }

    [Fact]
    public void AllPositive_SumsCorrectly()
    {
        var r = Make(demIn: 10000, atgIn: 5000, wu: 3000);
        // (10000-0)+(5000-0)+3000 = 18000
        r.TotalCents.Should().Be(18000);
    }

    [Fact]
    public void Ausgaben_ReducesTotal()
    {
        var r = Make(demIn: 10000, aus: 3000);
        r.TotalCents.Should().Be(7000);
    }

    [Fact]
    public void Schulden_ReducesTotal()
    {
        var r = Make(demIn: 10000, sch: 2000);
        r.TotalCents.Should().Be(8000);
    }

    [Fact]
    public void Kaase_NotIncludedInTotal()
    {
        var r = Make(demIn: 5000, kaase: 99999);
        r.TotalCents.Should().Be(5000);
    }

    [Fact]
    public void NegativeMoneyGram_ReducesTotal()
    {
        var r = Make(demIn: 10000, mg: -2000);
        r.TotalCents.Should().Be(8000);
    }

    [Fact]
    public void AllZero_TotalIsZero()
    {
        var r = Make();
        r.TotalCents.Should().Be(0);
    }

    [Fact]
    public void DemcomNet_DifferenceCalculatedCorrectly()
    {
        var r = Make(demIn: 8000, demOut: 3000);
        // net = 5000
        r.TotalCents.Should().Be(5000);
    }

    [Fact]
    public void AllExpenses_TotalNegative()
    {
        var r = Make(aus: 5000, sch: 3000);
        r.TotalCents.Should().Be(-8000);
    }

    [Fact]
    public void EcPayments_AddsToTotal()
    {
        var r = Make(ec: 7500);
        r.TotalCents.Should().Be(7500);
    }
}
