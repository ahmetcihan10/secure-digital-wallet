using DigitalWallet.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DigitalWallet.Infrastructure.Persistence.Converters;

/// <summary>
/// <see cref="Currency"/> value object'ini ISO-4217 kodu olarak saklar.
/// </summary>
internal sealed class CurrencyConverter : ValueConverter<Currency, string>
{
    public CurrencyConverter()
        : base(c => c.Code, code => Currency.From(code))
    {
    }
}
