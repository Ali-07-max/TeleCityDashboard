using TeleCity.Domain.Enums;

namespace TeleCity.Domain.Entities;

public class FundAccount
{
    public int FundAccountId { get; set; }
    public string PersonName { get; set; } = string.Empty;
    public string? ContactInfo { get; set; }
    public bool IsActive { get; set; } = true;
    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<FundTransaction> Transactions { get; set; } = new List<FundTransaction>();

    /// <summary>
    /// Balance = SUM(Receive) - SUM(Return) + SUM(Correction[signed])
    /// </summary>
    public long CurrentBalanceCents
    {
        get
        {
            long balance = 0;
            foreach (var t in Transactions)
            {
                balance += t.Type switch
                {
                    FundTransactionType.Receive    =>  t.AmountCents,
                    FundTransactionType.Return     => -t.AmountCents,
                    FundTransactionType.Correction =>  t.AmountCents,  // signed
                    _ => 0
                };
            }
            return balance;
        }
    }
}

public class FundTransaction
{
    public int TxId { get; set; }
    public int FundAccountId { get; set; }
    public DateTime Date { get; set; }
    public FundTransactionType Type { get; set; }

    /// <summary>Absolute for Receive/Return, signed for Correction.</summary>
    public long AmountCents { get; set; }

    public string? Note { get; set; }
    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public FundAccount Account { get; set; } = null!;
}

public class AuditLog
{
    public long LogId { get; set; }
    public int UserId { get; set; }
    public string Role { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public AuditActionType ActionType { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public long? AmountCents { get; set; }
    public string? BeforeJson { get; set; }
    public string? AfterJson { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAtLocal { get; set; } = DateTime.Now;

    public User User { get; set; } = null!;
}

public class AppSetting
{
    public int AppSettingId { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
