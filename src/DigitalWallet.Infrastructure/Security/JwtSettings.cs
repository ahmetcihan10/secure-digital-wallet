using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace DigitalWallet.Infrastructure.Security;

public sealed class JwtSettings
{
    public const string SectionName = "JwtSettings";
    public const int MinSecretKeyLength = 32;

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    /// <summary>HASSAS: appsettings içine yazılmaz; User Secrets / ortam değişkeni (<c>JwtSettings__SecretKey</c>) ile verilir.</summary>
    public string SecretKey { get; set; } = string.Empty;

    public int AccessTokenExpirationMinutes { get; set; } = 15;

    public int RefreshTokenExpirationDays { get; set; } = 7;

    /// <summary>Ayarları doğrular ve HS256 için simetrik imza anahtarını üretir.</summary>
    public SymmetricSecurityKey CreateSigningKey()
    {
        if (string.IsNullOrWhiteSpace(SecretKey) || SecretKey.Length < MinSecretKeyLength)
        {
            throw new InvalidOperationException(
                $"'{SectionName}:SecretKey' tanımlı değil veya {MinSecretKeyLength} karakterden kısa. " +
                $"Yerel geliştirmede 'dotnet user-secrets set \"{SectionName}:SecretKey\" \"<güvenli değer>\" --project src/DigitalWallet.API' " +
                $"veya '{SectionName}__SecretKey' ortam değişkenini kullanın.");
        }

        if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience))
        {
            throw new InvalidOperationException($"'{SectionName}:Issuer' ve '{SectionName}:Audience' tanımlı olmalıdır.");
        }

        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SecretKey));
    }
}
