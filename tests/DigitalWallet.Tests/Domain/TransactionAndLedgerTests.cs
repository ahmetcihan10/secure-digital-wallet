using DigitalWallet.Domain.Common;
using DigitalWallet.Domain.Entities;
using DigitalWallet.Domain.Enums;
using DigitalWallet.Domain.Events;
using DigitalWallet.Domain.Exceptions;
using DigitalWallet.Domain.ValueObjects;
using FluentAssertions;

namespace DigitalWallet.Tests.Domain;

public sealed class TransactionAndLedgerTests
{
    [Fact]
    public void CreateDeposit_ValidInputs_ShouldCreatePendingDepositTransaction()
    {
        var idempotencyKey = Guid.NewGuid();
        var targetWalletId = Guid.NewGuid();

        var transaction = Transaction.CreateDeposit(
            idempotencyKey,
            targetWalletId,
            Money.Of(500.1250m, Currency.TRY),
            "corr-deposit-01",
            "Banka havalesi");

        transaction.Type.Should().Be(TransactionType.Deposit);
        transaction.Status.Should().Be(TransactionStatus.Pending);
        transaction.SourceWalletId.Should().BeNull();
        transaction.TargetWalletId.Should().Be(targetWalletId);
        transaction.Amount.Should().Be(500.1250m);
        transaction.Currency.Should().Be(Currency.TRY);
        transaction.IdempotencyKey.Should().Be(idempotencyKey);
        transaction.CorrelationId.Should().Be("corr-deposit-01");
        transaction.Description.Should().Be("Banka havalesi");
    }

    [Fact]
    public void CreateWithdraw_ValidInputs_ShouldCreatePendingWithdrawTransaction()
    {
        var sourceWalletId = Guid.NewGuid();

        var transaction = Transaction.CreateWithdraw(
            Guid.NewGuid(),
            sourceWalletId,
            Money.Of(250m, Currency.USD),
            "corr-withdraw-01");

        transaction.Type.Should().Be(TransactionType.Withdraw);
        transaction.Status.Should().Be(TransactionStatus.Pending);
        transaction.SourceWalletId.Should().Be(sourceWalletId);
        transaction.TargetWalletId.Should().BeNull();
    }

    [Fact]
    public void CreateTransfer_SameSourceAndTargetWallet_ShouldThrowDomainException()
    {
        var sameWalletId = Guid.NewGuid();

        var act = () => Transaction.CreateTransfer(
            Guid.NewGuid(),
            sameWalletId,
            sameWalletId,
            Money.Of(100m, Currency.TRY),
            "corr-same-wallet");

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void CreateTransaction_WithZeroAmount_ShouldThrowDomainException()
    {
        var depositZero = () => Transaction.CreateDeposit(
            Guid.NewGuid(), Guid.NewGuid(), Money.Zero(Currency.TRY), "corr-zero-1");
        var withdrawZero = () => Transaction.CreateWithdraw(
            Guid.NewGuid(), Guid.NewGuid(), Money.Zero(Currency.TRY), "corr-zero-2");
        var transferZero = () => Transaction.CreateTransfer(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Money.Zero(Currency.TRY), "corr-zero-3");

        depositZero.Should().Throw<DomainException>();
        withdrawZero.Should().Throw<DomainException>();
        transferZero.Should().Throw<DomainException>();
    }

    [Fact]
    public void MarkCompleted_FromPending_ShouldTransitionAndRaiseCompletedDomainEvent()
    {
        var transaction = Transaction.CreateTransfer(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Money.Of(320.50m, Currency.EUR),
            "corr-complete-01");

        transaction.MarkCompleted();

        transaction.Status.Should().Be(TransactionStatus.Completed);
        transaction.UpdatedAt.Should().NotBeNull();
        transaction.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<TransactionCompletedDomainEvent>()
            .Which.Should().Match<TransactionCompletedDomainEvent>(e =>
                e.TransactionId == transaction.Id
                && e.Amount == 320.50m
                && e.CurrencyCode == "EUR"
                && e.CorrelationId == "corr-complete-01");
    }

    [Fact]
    public void MarkPendingReview_ThenMarkRejected_ShouldTransitionAndRaiseRejectedDomainEvent()
    {
        var transaction = Transaction.CreateTransfer(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Money.Of(750m, Currency.TRY),
            "corr-review-reject");

        transaction.MarkPendingReview(0.6500m);

        transaction.Status.Should().Be(TransactionStatus.PendingReview);
        transaction.FraudScore.Should().Be(0.6500m);
        transaction.DomainEvents.Should().BeEmpty();

        transaction.MarkRejected(0.9100m);

        transaction.Status.Should().Be(TransactionStatus.Rejected);
        transaction.FraudScore.Should().Be(0.9100m);
        transaction.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<TransactionRejectedDomainEvent>()
            .Which.Should().Match<TransactionRejectedDomainEvent>(e =>
                e.TransactionId == transaction.Id
                && e.Amount == 750m
                && e.CurrencyCode == "TRY"
                && e.CorrelationId == "corr-review-reject");
    }

    [Fact]
    public void MarkPendingReview_ThenMarkCompleted_ShouldSucceedAndRaiseCompletedDomainEvent()
    {
        var transaction = Transaction.CreateDeposit(
            Guid.NewGuid(), Guid.NewGuid(), Money.Of(100m, Currency.TRY), "corr-review-ok");
        transaction.MarkPendingReview(0.55m);

        transaction.MarkCompleted();

        transaction.Status.Should().Be(TransactionStatus.Completed);
        transaction.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<TransactionCompletedDomainEvent>();
    }

    [Fact]
    public void InvalidStatusTransitions_ShouldThrowDomainException()
    {
        var completed = Transaction.CreateDeposit(
            Guid.NewGuid(), Guid.NewGuid(), Money.Of(100m, Currency.TRY), "corr-inv-1");
        completed.MarkCompleted();

        var rejected = Transaction.CreateDeposit(
            Guid.NewGuid(), Guid.NewGuid(), Money.Of(100m, Currency.TRY), "corr-inv-2");
        rejected.MarkRejected(0.95m);

        var failed = Transaction.CreateDeposit(
            Guid.NewGuid(), Guid.NewGuid(), Money.Of(100m, Currency.TRY), "corr-inv-3");
        failed.MarkFailed();

        var pendingReview = Transaction.CreateDeposit(
            Guid.NewGuid(), Guid.NewGuid(), Money.Of(100m, Currency.TRY), "corr-inv-4");
        pendingReview.MarkPendingReview(0.60m);

        var completeAgain = () => completed.MarkCompleted();
        var rejectCompleted = () => completed.MarkRejected(0.90m);
        var completeRejected = () => rejected.MarkCompleted();
        var completeFailed = () => failed.MarkCompleted();
        var failPendingReview = () => pendingReview.MarkFailed();

        completeAgain.Should().Throw<DomainException>();
        rejectCompleted.Should().Throw<DomainException>();
        completeRejected.Should().Throw<DomainException>();
        completeFailed.Should().Throw<DomainException>();
        failPendingReview.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(1.01)]
    public void FraudScoreOutOfUnitRange_ShouldThrowDomainException(decimal invalidScore)
    {
        var transaction = Transaction.CreateDeposit(
            Guid.NewGuid(), Guid.NewGuid(), Money.Of(100m, Currency.TRY), "corr-score");

        var reviewAct = () => transaction.MarkPendingReview(invalidScore);
        var rejectAct = () => transaction.MarkRejected(invalidScore);
        var setScoreAct = () => transaction.SetFraudScore(invalidScore);

        reviewAct.Should().Throw<DomainException>();
        rejectAct.Should().Throw<DomainException>();
        setScoreAct.Should().Throw<DomainException>();
    }

    [Fact]
    public void LedgerEntryCreate_ValidInputs_ShouldBeImmutableAndPopulateProperties()
    {
        var txId = Guid.NewGuid();
        var walletId = Guid.NewGuid();

        var entry = LedgerEntry.Create(txId, walletId, LedgerEntryType.Debit, 125.5000m, -125.5000m);

        entry.Id.Should().NotBe(Guid.Empty);
        entry.TransactionId.Should().Be(txId);
        entry.WalletId.Should().Be(walletId);
        entry.EntryType.Should().Be(LedgerEntryType.Debit);
        entry.Amount.Should().Be(125.5000m);
        entry.BalanceAfter.Should().Be(-125.5000m);
        entry.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void LedgerEntry_ShouldNotInheritBaseEntityAndShouldExposeNoPublicSetters()
    {
        var type = typeof(LedgerEntry);

        type.IsAssignableTo(typeof(BaseEntity)).Should().BeFalse();
        type.GetProperty("UpdatedAt").Should().BeNull();
        type.GetProperties().Should().OnlyContain(p => p.SetMethod == null || !p.SetMethod.IsPublic);
    }

    [Fact]
    public void LedgerEntryCreate_WithEmptyGuidsOrInvalidAmount_ShouldThrowDomainException()
    {
        var validId = Guid.NewGuid();

        var emptyTx = () => LedgerEntry.Create(Guid.Empty, validId, LedgerEntryType.Credit, 10m, 10m);
        var emptyWallet = () => LedgerEntry.Create(validId, Guid.Empty, LedgerEntryType.Credit, 10m, 10m);
        var zeroAmount = () => LedgerEntry.Create(validId, validId, LedgerEntryType.Credit, 0m, 10m);
        var negativeAmount = () => LedgerEntry.Create(validId, validId, LedgerEntryType.Credit, -5m, 10m);
        var excessPrecision = () => LedgerEntry.Create(validId, validId, LedgerEntryType.Credit, 1.12345m, 10m);

        emptyTx.Should().Throw<DomainException>();
        emptyWallet.Should().Throw<DomainException>();
        zeroAmount.Should().Throw<DomainException>();
        negativeAmount.Should().Throw<DomainException>();
        excessPrecision.Should().Throw<DomainException>();
    }
}
