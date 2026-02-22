using FluentAssertions;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;
using Xunit;

namespace TeleCity.Tests.Domain;

public class FundBalanceTests
{
    private static FundAccount MakeAccount(params (FundTransactionType type, long amount)[] txs)
    {
        var account = new FundAccount { FundAccountId = 1, PersonName = "Test" };
        foreach (var (type, amount) in txs)
        {
            account.Transactions.Add(new FundTransaction
            {
                TxId          = account.Transactions.Count + 1,
                FundAccountId = 1,
                Type          = type,
                AmountCents   = amount,
                Date          = DateTime.Today,
                CreatedBy     = 1
            });
        }
        return account;
    }

    [Fact]
    public void SingleReceive_BalanceEqualsAmount()
    {
        var acct = MakeAccount((FundTransactionType.Receive, 5000));
        acct.CurrentBalanceCents.Should().Be(5000);
    }

    [Fact]
    public void ReceiveAndReturn_BalanceReduced()
    {
        var acct = MakeAccount(
            (FundTransactionType.Receive, 8000),
            (FundTransactionType.Return, 3000));
        acct.CurrentBalanceCents.Should().Be(5000);
    }

    [Fact]
    public void FullReturn_BalanceIsZero()
    {
        var acct = MakeAccount(
            (FundTransactionType.Receive, 6000),
            (FundTransactionType.Return, 6000));
        acct.CurrentBalanceCents.Should().Be(0);
    }

    [Fact]
    public void PositiveCorrection_IncreasesBalance()
    {
        var acct = MakeAccount(
            (FundTransactionType.Receive, 4000),
            (FundTransactionType.Correction, 1000));
        acct.CurrentBalanceCents.Should().Be(5000);
    }

    [Fact]
    public void NegativeCorrection_DecreasesBalance()
    {
        var acct = MakeAccount(
            (FundTransactionType.Receive, 4000),
            (FundTransactionType.Correction, -500));
        acct.CurrentBalanceCents.Should().Be(3500);
    }

    [Fact]
    public void NoTransactions_BalanceIsZero()
    {
        var acct = new FundAccount();
        acct.CurrentBalanceCents.Should().Be(0);
    }

    [Fact]
    public void MultipleReceives_TotalIsSum()
    {
        var acct = MakeAccount(
            (FundTransactionType.Receive, 2000),
            (FundTransactionType.Receive, 3000));
        acct.CurrentBalanceCents.Should().Be(5000);
    }
}
