using System.Reflection;
using DigitalWallet.Domain.Entities;
using DigitalWallet.Domain.Enums;
using DigitalWallet.Domain.Exceptions;
using DigitalWallet.Domain.ValueObjects;
using FluentAssertions;

namespace DigitalWallet.Tests.Domain;

public sealed class WalletDomainTests
{
    private static Wallet CreateUserWallet(Currency? currency = null)
        => Wallet.Create(Guid.NewGuid(), "TR-WALLET-0001", currency ?? Currency.TRY);

    private static Wallet CreateSystemWallet(Currency? currency = null)
        => Wallet.CreateSystemWallet(Guid.NewGuid(), "SYS-SETTLEMENT-TRY", currency ?? Currency.TRY);

    private static void ForceClosedStatus(Wallet wallet)
    {
        // EF Core tarafından Closed durumunda yüklenen cüzdanı simüle eder.
        typeof(Wallet)
            .GetProperty(nameof(Wallet.Status), BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(wallet, WalletStatus.Closed);
    }

    [Fact]
    public void Credit_OnActiveWallet_ShouldIncreaseBalanceAndSetUpdatedAt()
    {
        var wallet = CreateUserWallet();

        wallet.Credit(Money.Of(250.50m, Currency.TRY));

        wallet.Balance.Should().Be(250.50m);
        wallet.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public void Debit_OnActiveWalletWithSufficientBalance_ShouldDecreaseBalance()
    {
        var wallet = CreateUserWallet();
        wallet.Credit(Money.Of(500m, Currency.TRY));

        wallet.Debit(Money.Of(125.25m, Currency.TRY));

        wallet.Balance.Should().Be(374.75m);
    }

    [Fact]
    public void Debit_OnNormalWalletWithInsufficientBalance_ShouldThrowDomainException()
    {
        var wallet = CreateUserWallet();
        wallet.Credit(Money.Of(100m, Currency.TRY));

        var act = () => wallet.Debit(Money.Of(100.0001m, Currency.TRY));

        act.Should().Throw<DomainException>()
            .WithMessage("*Yetersiz bakiye*");
        wallet.Balance.Should().Be(100m);
    }

    [Fact]
    public void CreditOrDebit_WithZeroAmountOrCurrencyMismatch_ShouldThrowDomainException()
    {
        var wallet = CreateUserWallet(Currency.TRY);

        var creditZero = () => wallet.Credit(Money.Zero(Currency.TRY));
        var debitZero = () => wallet.Debit(Money.Zero(Currency.TRY));
        var creditWrongCurrency = () => wallet.Credit(Money.Of(10m, Currency.USD));
        var debitWrongCurrency = () => wallet.Debit(Money.Of(10m, Currency.EUR));

        creditZero.Should().Throw<DomainException>();
        debitZero.Should().Throw<DomainException>();
        creditWrongCurrency.Should().Throw<DomainException>();
        debitWrongCurrency.Should().Throw<DomainException>();
    }

    [Fact]
    public void FreezeAndActivate_OnNormalWallet_ShouldTransitionStatusAndBlockOperationsWhileFrozen()
    {
        var wallet = CreateUserWallet();
        wallet.Credit(Money.Of(200m, Currency.TRY));

        wallet.Freeze();
        wallet.Status.Should().Be(WalletStatus.Frozen);

        var creditWhileFrozen = () => wallet.Credit(Money.Of(50m, Currency.TRY));
        var debitWhileFrozen = () => wallet.Debit(Money.Of(50m, Currency.TRY));
        creditWhileFrozen.Should().Throw<DomainException>();
        debitWhileFrozen.Should().Throw<DomainException>();

        wallet.Activate();
        wallet.Status.Should().Be(WalletStatus.Active);

        wallet.Debit(Money.Of(50m, Currency.TRY));
        wallet.Balance.Should().Be(150m);
    }

    [Fact]
    public void Operations_OnClosedWallet_ShouldThrowDomainException()
    {
        var wallet = CreateUserWallet();
        wallet.Credit(Money.Of(100m, Currency.TRY));
        ForceClosedStatus(wallet);

        var credit = () => wallet.Credit(Money.Of(10m, Currency.TRY));
        var debit = () => wallet.Debit(Money.Of(10m, Currency.TRY));
        var freeze = () => wallet.Freeze();
        var activate = () => wallet.Activate();

        credit.Should().Throw<DomainException>();
        debit.Should().Throw<DomainException>();
        freeze.Should().Throw<DomainException>();
        activate.Should().Throw<DomainException>();
    }

    [Fact]
    public void Freeze_OnSystemWallet_ShouldThrowDomainException()
    {
        var systemWallet = CreateSystemWallet();

        var act = () => systemWallet.Freeze();

        act.Should().Throw<DomainException>();
        systemWallet.Status.Should().Be(WalletStatus.Active);
    }

    [Fact]
    public void Debit_OnSystemWallet_ShouldAllowNegativeBalance()
    {
        var systemWallet = CreateSystemWallet();

        systemWallet.Debit(Money.Of(1_000.2500m, Currency.TRY));

        systemWallet.IsSystemWallet.Should().BeTrue();
        systemWallet.Balance.Should().Be(-1_000.2500m);
    }
}
