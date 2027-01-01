using System.Globalization;
using System.Security.Cryptography;
using DigitalWallet.Application.Common.Interfaces;

namespace DigitalWallet.Infrastructure.Security;

/// <summary>
/// PBKDF2 (HMAC-SHA256) tabanlı parola özetleyici.
/// Format: <c>PBKDF2-SHA256$600000$&lt;saltBase64&gt;$&lt;hashBase64&gt;</c>
/// </summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    public const string FormatPrefix = "PBKDF2-SHA256";
    public const int Iterations = 600_000;
    public const int SaltSizeBytes = 16;
    public const int HashSizeBytes = 32;

    // Saklı özetteki iterasyon değeri için makul üst sınır (kötü niyetli/bozuk kayıtla CPU tüketimini önler).
    private const int MaxAcceptedIterations = 5_000_000;

    public string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSizeBytes);

        return string.Join(
            '$',
            FormatPrefix,
            Iterations.ToString(CultureInfo.InvariantCulture),
            Convert.ToBase64String(salt),
            Convert.ToBase64String(hash));
    }

    public bool Verify(string password, string passwordHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(passwordHash))
        {
            return false;
        }

        var parts = passwordHash.Split('$');
        if (parts.Length != 4 || !string.Equals(parts[0], FormatPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var iterations)
            || iterations <= 0
            || iterations > MaxAcceptedIterations)
        {
            return false;
        }

        byte[] salt;
        byte[] expectedHash;
        try
        {
            salt = Convert.FromBase64String(parts[2]);
            expectedHash = Convert.FromBase64String(parts[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        if (salt.Length != SaltSizeBytes || expectedHash.Length != HashSizeBytes)
        {
            return false;
        }

        var actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, HashSizeBytes);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}
