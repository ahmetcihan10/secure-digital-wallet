using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Domain.Entities;

namespace DigitalWallet.Application.Features.Auth;

public sealed record AuthTokenResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    Guid UserId,
    string Email,
    string FullName,
    string Role)
{
    internal static AuthTokenResponse From(User user, AccessTokenResult access, RefreshTokenResult refresh)
        => new(
            access.Token,
            access.ExpiresAt,
            refresh.Token,
            refresh.ExpiresAt,
            user.Id,
            user.Email,
            user.FullName,
            user.Role.ToString());
}
