using FluentAssertions;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;
using Xunit;

namespace TeleCity.Tests.Domain;

public class DebtBalanceTests
{
    private static DebtAccount MakeAccount(params (DebtTransactionType type, long amount)[] txs)
    {
        var account = new DebtAccount { DebtAccountId = 1, DebtorId = 1 };
        foreach (var (type, amount) in txs)
        {
            account.Transactions.Add(new DebtTransaction
            {
                TxId          = account.Transactions.Count + 1,
                DebtorId      = 1,
                DebtAccountId = 1,
                Type          = type,
                AmountCents   = amount,
                Date          = DateTime.Today,
                CreatedBy     = 1
            });
        }
        return account;
    }

    [Fact]
    public void SingleIssue_BalanceEqualsAmount()
    {
        var acct = MakeAccount((DebtTransactionType.Issue, 10000));
        acct.OutstandingBalanceCents.Should().Be(10000);
    }

    [Fact]
    public void IssueAndRepayment_BalanceReduced()
    {
        var acct = MakeAccount(
            (DebtTransactionType.Issue, 10000),
            (DebtTransactionType.Repayment, 3000));
        acct.OutstandingBalanceCents.Should().Be(7000);
    }

    [Fact]
    public void PaidBalance_ZerosOutstanding()
    {
        var acct = MakeAccount(
            (DebtTransactionType.Issue, 10000),
            (DebtTransactionType.PaidBalance, 10000));
        acct.OutstandingBalanceCents.Should().Be(0);
    }

    [Fact]
    public void PositiveCorrection_IncreasesBalance()
    {
        var acct = MakeAccount(
            (DebtTransactionType.Issue, 5000),
            (DebtTransactionType.Correction, 2000));
        acct.OutstandingBalanceCents.Should().Be(7000);
    }

    [Fact]
    public void NegativeCorrection_DecreasesBalance()
    {
        var acct = MakeAccount(
            (DebtTransactionType.Issue, 5000),
            (DebtTransactionType.Correction, -1500));
        acct.OutstandingBalanceCents.Should().Be(3500);
    }

    [Fact]
    public void NoTransactions_BalanceIsZero()
    {
        var acct = new DebtAccount();
        acct.OutstandingBalanceCents.Should().Be(0);
    }

    [Fact]
    public void MultipleIssues_TotalIsSum()
    {
        var acct = MakeAccount(
            (DebtTransactionType.Issue, 5000),
            (DebtTransactionType.Issue, 3000));
        acct.OutstandingBalanceCents.Should().Be(8000);
    }

    [Fact]
    public void FullRepaymentSequence_BalanceIsZero()
    {
        var acct = MakeAccount(
            (DebtTransactionType.Issue, 8000),
            (DebtTransactionType.Repayment, 3000),
            (DebtTransactionType.Repayment, 5000));
        acct.OutstandingBalanceCents.Should().Be(0);
    }

    [Fact]
    public void OverRepayment_BalanceNegative()
    {
        // Edge case: repayment exceeds issued amount
        var acct = MakeAccount(
            (DebtTransactionType.Issue, 5000),
            (DebtTransactionType.Repayment, 7000));
        acct.OutstandingBalanceCents.Should().Be(-2000);
    }
}
