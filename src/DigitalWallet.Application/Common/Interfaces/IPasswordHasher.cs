namespace DigitalWallet.Application.Common.Interfaces;

public interface IPasswordHasher
{
    /// <summary>Parolayı <c>PBKDF2-SHA256$iterasyon$saltBase64$hashBase64</c> formatında özetler.</summary>
    string Hash(string password);

    /// <summary>Parolayı saklı özetle sabit zamanlı karşılaştırır. Bozuk formatta istisna atmadan <c>false</c> döner.</summary>
    bool Verify(string password, string passwordHash);
}
