using DigitalWallet.Domain.Exceptions;

namespace DigitalWallet.Domain.Common;

/// <summary>
/// Domain katmanı içi ortak doğrulama yardımcıları.
/// </summary>
internal static class DomainGuard
{
    public const int MaxDecimalPlaces = 4;

    public static string AgainstNullOrWhiteSpace(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{fieldName} boş olamaz.");
        }

        return value;
    }

    public static Guid AgainstEmpty(Guid value, string fieldName)
    {
        if (value == Guid.Empty)
        {
            throw new DomainException($"{fieldName} boş olamaz.");
        }

        return value;
    }

    public static void AgainstExcessPrecision(decimal value, string fieldName)
    {
        if (decimal.Round(value, MaxDecimalPlaces) != value)
        {
            throw new DomainException($"{fieldName} en fazla {MaxDecimalPlaces} ondalık basamak içerebilir.");
        }
    }

    public static void AgainstNonPositive(decimal value, string fieldName)
    {
        if (value <= 0)
        {
            throw new DomainException($"{fieldName} sıfırdan büyük olmalıdır.");
        }
    }

    public static void AgainstOutOfUnitRange(decimal value, string fieldName)
    {
        if (value < 0 || value > 1)
        {
            throw new DomainException($"{fieldName} 0 ile 1 arasında olmalıdır.");
        }
    }

    public static TEnum AgainstUndefined<TEnum>(TEnum value, string fieldName)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new DomainException($"{fieldName} geçersiz: {value}.");
        }

        return value;
    }
}
