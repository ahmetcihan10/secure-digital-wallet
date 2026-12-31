using DigitalWallet.Domain.Exceptions;
using DigitalWallet.Domain.ValueObjects;
using FluentAssertions;

namespace DigitalWallet.Tests.Domain;

public sealed class MoneyAndCurrencyTests
{
    [Theory]
    [InlineData("TRY", "TRY")]
    [InlineData("USD", "USD")]
    [InlineData("EUR", "EUR")]
    [InlineData(" try ", "TRY")]
    [InlineData("eur", "EUR")]
    public void CurrencyFrom_SupportedCode_ShouldReturnNormalizedCurrency(string input, string expectedCode)
    {
        var currency = Currency.From(input);

        currency.Code.Should().Be(expectedCode);
        currency.ToString().Should().Be(expectedCode);
    }

    [Fact]
    public void CurrencySupported_ShouldContainTryUsdAndEur()
    {
        Currency.Supported.Should().BeEquivalentTo([Currency.TRY, Currency.USD, Currency.EUR]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("GBP")]
    [InlineData("TL")]
    [InlineData("INVALID")]
    public void CurrencyFrom_InvalidOrEmptyCode_ShouldThrowDomainException(string invalidCode)
    {
        var act = () => Currency.From(invalidCode);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void MoneyOf_NegativeAmount_ShouldThrowDomainException()
    {
        var act = () => Money.Of(-0.0001m, Currency.TRY);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(1.12345)]
    [InlineData(0.00001)]
    [InlineData(99.99999)]
    public void MoneyOf_MoreThanFourDecimalPlaces_ShouldThrowDomainException(decimal amount)
    {
        var act = () => Money.Of(amount, Currency.TRY);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(100.1234)]
    [InlineData(0.0001)]
    public void MoneyOf_ValidPrecisionUpToFourDecimalPlaces_ShouldSucceed(decimal amount)
    {
        var money = Money.Of(amount, Currency.USD);

        money.Amount.Should().Be(amount);
        money.Currency.Should().Be(Currency.USD);
    }

    [Fact]
    public void MoneyOf_Numeric18Scale4MaxBoundary_ShouldSucceed()
    {
        const decimal maxNumeric18Scale4 = 99_999_999_999_999.9999m;

        var money = Money.Of(maxNumeric18Scale4, Currency.TRY);

        money.Amount.Should().Be(maxNumeric18Scale4);
        money.Currency.Should().Be(Currency.TRY);
    }

    [Fact]
    public void MoneyZero_ShouldCreateZeroAmountWithGivenCurrency()
    {
        var zero = Money.Zero(Currency.EUR);

        zero.Amount.Should().Be(0m);
        zero.Currency.Should().Be(Currency.EUR);
    }

    [Fact]
    public void MoneyAdd_SameCurrency_ShouldReturnSum()
    {
        var left = Money.Of(150.2500m, Currency.TRY);
        var right = Money.Of(49.7505m, Currency.TRY);

        var result = left.Add(right);

        result.Should().Be(Money.Of(200.0005m, Currency.TRY));
    }

    [Fact]
    public void MoneyAdd_DifferentCurrency_ShouldThrowDomainException()
    {
        var tryMoney = Money.Of(100m, Currency.TRY);
        var usdMoney = Money.Of(10m, Currency.USD);

        var act = () => tryMoney.Add(usdMoney);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void MoneySubtract_SameCurrencyAndSufficientAmount_ShouldReturnDifference()
    {
        var left = Money.Of(100.5000m, Currency.EUR);
        var right = Money.Of(100.5000m, Currency.EUR);

        var result = left.Subtract(right);

        result.Should().Be(Money.Zero(Currency.EUR));
    }

    [Fact]
    public void MoneySubtract_DifferentCurrency_ShouldThrowDomainException()
    {
        var tryMoney = Money.Of(100m, Currency.TRY);
        var eurMoney = Money.Of(10m, Currency.EUR);

        var act = () => tryMoney.Subtract(eurMoney);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void MoneySubtract_WhenResultWouldBeNegative_ShouldThrowDomainException()
    {
        var left = Money.Of(50m, Currency.TRY);
        var right = Money.Of(50.0001m, Currency.TRY);

        var act = () => left.Subtract(right);

        act.Should().Throw<DomainException>();
    }
}
