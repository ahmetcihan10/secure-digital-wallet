using DigitalWallet.Domain.Common;
using DigitalWallet.Domain.Exceptions;

namespace DigitalWallet.Domain.ValueObjects;

public sealed record Money
{
    public decimal Amount { get; private init; }

    public Currency Currency { get; private init; } = null!;

    // EF Core için
    private Money()
    {
    }

    private Money(decimal amount, Currency currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public static Money Of(decimal amount, Currency currency)
    {
        if (currency is null)
        {
            throw new DomainException("Para birimi belirtilmelidir.");
        }

        if (amount < 0)
        {
            throw new DomainException("Tutar negatif olamaz.");
        }

        DomainGuard.AgainstExcessPrecision(amount, "Tutar");

        return new Money(amount, currency);
    }

    public static Money Zero(Currency currency) => Of(0m, currency);

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return Of(Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);

        var result = Amount - other.Amount;
        if (result < 0)
        {
            throw new DomainException("Çıkarma işleminin sonucu negatif olamaz.");
        }

        return Of(result, Currency);
    }

    private void EnsureSameCurrency(Money other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (other.Currency != Currency)
        {
            throw new DomainException(
                $"Farklı para birimleri arasında işlem yapılamaz: {Currency} / {other.Currency}.");
        }
    }

    public override string ToString() => $"{Amount:0.####} {Currency}";
}
