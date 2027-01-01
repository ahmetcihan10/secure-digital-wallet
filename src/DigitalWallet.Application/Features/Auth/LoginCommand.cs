using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Domain.Exceptions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalWallet.Application.Features.Auth;

public sealed record LoginCommand(string Email, string Password) : IRequest<AuthTokenResponse>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("E-posta alanı boş olamaz.")
            .MaximumLength(256).WithMessage("E-posta en fazla 256 karakter olabilir.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Şifre alanı boş olamaz.")
            .MaximumLength(128).WithMessage("Şifre en fazla 128 karakter olabilir.");
    }
}

public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, AuthTokenResponse>
{
    private const string InvalidCredentialsMessage = "Geçersiz e-posta veya şifre.";

    // Kullanıcı bulunamadığında da bir PBKDF2 doğrulaması yapılarak yanıt süresinden
    // kullanıcı varlığının sızdırılması (timing side-channel / user enumeration) engellenir.
    private const string DummyPasswordHash =
        "PBKDF2-SHA256$600000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";

    private readonly IApplicationDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public LoginCommandHandler(
        IApplicationDbContext dbContext,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<AuthTokenResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        var passwordValid = _passwordHasher.Verify(request.Password, user?.PasswordHash ?? DummyPasswordHash);

        if (user is null || !user.IsActive || !passwordValid)
        {
            throw new UnauthorizedException(InvalidCredentialsMessage);
        }

        var accessToken = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken();

        user.SetRefreshToken(refreshToken.TokenHash, refreshToken.ExpiresAt);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return AuthTokenResponse.From(user, accessToken, refreshToken);
    }
}
