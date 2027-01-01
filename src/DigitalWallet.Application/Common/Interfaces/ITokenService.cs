using DigitalWallet.Domain.Entities;

namespace DigitalWallet.Application.Common.Interfaces;

public sealed record AccessTokenResult(string Token, DateTime ExpiresAt);

/// <param name="Token">İstemciye dönülen ham refresh token (veritabanında saklanmaz).</param>
/// <param name="TokenHash">Veritabanında saklanacak SHA-256 özeti.</param>
/// <param name="ExpiresAt">UTC son kullanma zamanı.</param>
public sealed record RefreshTokenResult(string Token, string TokenHash, DateTime ExpiresAt);

public interface ITokenService
{
    AccessTokenResult GenerateAccessToken(User user);

    RefreshTokenResult GenerateRefreshToken();

    string HashRefreshToken(string refreshToken);
}
