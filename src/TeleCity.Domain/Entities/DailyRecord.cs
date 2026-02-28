using TeleCity.Domain.Enums;

namespace TeleCity.Domain.Entities;

public class DailyRecord
{
    public int DailyRecordId { get; set; }

    /// <summary>Date only (time component always 00:00:00).</summary>
    public DateTime Date { get; set; }

    // ── Money fields stored as integer cents ──────────────────────────────
    public long DemcomIncomeCents { get; set; }
    public long DemcomExpenseCents { get; set; }
    public long ATGIncomeCents { get; set; }
    public long ATGExpenseCents { get; set; }
    public long WesternUnionCents { get; set; }   // Can be negative
    public long MoneyGramCents { get; set; }       // Can be negative
    public long RIACents { get; set; }             // Can be negative
    public long SonstigeCents { get; set; }
    public long TelfazCents { get; set; }
    public long AusgabenCents { get; set; }
    public long SchuldenCents { get; set; }
    public string SchuldnerInfo { get; set; } = string.Empty;
    public long EcPaymentsCents { get; set; }
    public long KaaseCents { get; set; }           // Cash balance — NOT in Total calc
    public long TotalCents { get; set; }           // Computed — see ComputeTotal()
    public long DifferenceCents { get; set; }      // Computed: KaaseCents - TotalCents

    public RecordStatus Status { get; set; } = RecordStatus.Active;

    /// <summary>Groups all revisions of a record together.</summary>
    public Guid RevisionGroupId { get; set; } = Guid.NewGuid();

    /// <summary>Dynamic company balances (for future extensibility).</summary>
    public List<DailyRecordCompanyBalance> CompanyBalances { get; set; } = new();

    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// TOTAL = (DemcomIncome - DemcomExpense)
    ///       + (ATGIncome    - ATGExpense)
    ///       + WesternUnion + MoneyGram + RIA
    ///       + Sonstige + Telfaz
    ///       - Ausgaben - Schulden
    ///       + EcPayments
    ///
    /// KaaseCents is cash-balance snapshot, NOT included in the daily total.
    /// </summary>
    public void ComputeTotal()
    {
        TotalCents =
            (DemcomIncomeCents - DemcomExpenseCents) +
            (ATGIncomeCents    - ATGExpenseCents)    +
            WesternUnionCents +
            MoneyGramCents    +
            RIACents          +
            SonstigeCents     +
            TelfazCents       -
            AusgabenCents     -
            SchuldenCents     +
            EcPaymentsCents;
    }

    /// <summary>
    /// Difference = KaaseCents (Cash) - TotalCents
    /// Positive = cash surplus, Negative = cash shortage
    /// </summary>
    public void ComputeDifference()
    {
        DifferenceCents = KaaseCents - TotalCents;
    }
}
