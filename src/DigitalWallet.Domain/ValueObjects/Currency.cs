using DigitalWallet.Domain.Exceptions;

namespace DigitalWallet.Domain.ValueObjects;

public sealed record Currency
{
    public static readonly Currency TRY = new("TRY");
    public static readonly Currency USD = new("USD");
    public static readonly Currency EUR = new("EUR");

    public static IReadOnlyCollection<Currency> Supported { get; } = [TRY, USD, EUR];

    /// <summary>3 karakterli, büyük harf ISO-4217 para birimi kodu.</summary>
    public string Code { get; private init; } = string.Empty;

    // EF Core için
    private Currency()
    {
    }

    private Currency(string code)
    {
        Code = code;
    }

    public static Currency From(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("Para birimi kodu boş olamaz.");
        }

        var normalized = code.Trim().ToUpperInvariant();

        return Supported.FirstOrDefault(c => c.Code == normalized)
            ?? throw new DomainException($"Desteklenmeyen para birimi: {normalized}.");
    }

    public override string ToString() => Code;
}
