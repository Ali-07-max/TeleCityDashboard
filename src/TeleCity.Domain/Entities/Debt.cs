using TeleCity.Domain.Enums;

namespace TeleCity.Domain.Entities;

public class Debtor
{
    public int DebtorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ContactInfo { get; set; }
    public bool IsActive { get; set; } = true;
    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DebtAccount? Account { get; set; }
}

public class DebtAccount
{
    public int DebtAccountId { get; set; }
    public int DebtorId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Debtor Debtor { get; set; } = null!;
    public ICollection<DebtTransaction> Transactions { get; set; } = new List<DebtTransaction>();

    /// <summary>
    /// Balance = SUM(Issue)
    ///         - SUM(Repayment)
    ///         - SUM(PaidBalance)
    ///         + SUM(Correction)   ← owner can issue positive or negative corrections
    /// </summary>
    public long OutstandingBalanceCents
    {
        get
        {
            long balance = 0;
            foreach (var t in Transactions)
            {
                balance += t.Type switch
                {
                    DebtTransactionType.Issue      =>  t.AmountCents,
                    DebtTransactionType.Repayment  => -t.AmountCents,
                    DebtTransactionType.PaidBalance=> -t.AmountCents,
                    DebtTransactionType.Correction =>  t.AmountCents,  // signed
                    _ => 0
                };
            }
            return balance;
        }
    }
}

public class DebtTransaction
{
    public int TxId { get; set; }
    public int DebtorId { get; set; }
    public int DebtAccountId { get; set; }
    public DateTime Date { get; set; }
    public DebtTransactionType Type { get; set; }

    /// <summary>
    /// Always stored as absolute value for Issue/Repayment/PaidBalance.
    /// For Correction: signed — positive adds to balance, negative subtracts.
    /// </summary>
    public long AmountCents { get; set; }

    public string? Note { get; set; }
    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int? ReferenceTxId { get; set; }

    public Debtor Debtor { get; set; } = null!;
    public DebtAccount Account { get; set; } = null!;
}
