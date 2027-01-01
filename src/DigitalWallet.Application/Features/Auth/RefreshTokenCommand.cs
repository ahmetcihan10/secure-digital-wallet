using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Domain.Exceptions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalWallet.Application.Features.Auth;

public sealed record RefreshTokenCommand(string RefreshToken) : IRequest<AuthTokenResponse>;

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithMessage("Refresh token alanı boş olamaz.")
            .MaximumLength(512).WithMessage("Refresh token geçersiz.");
    }
}

public sealed class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, AuthTokenResponse>
{
    private const string InvalidTokenMessage = "Geçersiz veya süresi dolmuş refresh token.";

    private readonly IApplicationDbContext _dbContext;
    private readonly ITokenService _tokenService;

    public RefreshTokenCommandHandler(IApplicationDbContext dbContext, ITokenService tokenService)
    {
        _dbContext = dbContext;
        _tokenService = tokenService;
    }

    public async Task<AuthTokenResponse> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var tokenHash = _tokenService.HashRefreshToken(request.RefreshToken);

        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.RefreshToken == tokenHash, cancellationToken);

        if (user is null
            || !user.IsActive
            || user.RefreshTokenExpiresAt is null
            || user.RefreshTokenExpiresAt <= DateTime.UtcNow)
        {
            throw new UnauthorizedException(InvalidTokenMessage);
        }

        // Refresh Token Rotation: eski token tek kullanımlıktır, her yenilemede yeni çift üretilir.
        var accessToken = _tokenService.GenerateAccessToken(user);
        var newRefreshToken = _tokenService.GenerateRefreshToken();

        user.SetRefreshToken(newRefreshToken.TokenHash, newRefreshToken.ExpiresAt);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return AuthTokenResponse.From(user, accessToken, newRefreshToken);
    }
}
