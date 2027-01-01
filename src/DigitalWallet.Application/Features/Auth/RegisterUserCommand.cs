using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Domain.Entities;
using DigitalWallet.Domain.Exceptions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalWallet.Application.Features.Auth;

public sealed record RegisterUserCommand(string Email, string Password, string FullName)
    : IRequest<RegisterUserResponse>;

public sealed record RegisterUserResponse(
    Guid UserId,
    string Email,
    string FullName,
    string Role,
    DateTime CreatedAt);

public sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("E-posta alanı boş olamaz.")
            .MaximumLength(256).WithMessage("E-posta en fazla 256 karakter olabilir.")
            .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Ad soyad alanı boş olamaz.")
            .MinimumLength(2).WithMessage("Ad soyad en az 2 karakter olmalıdır.")
            .MaximumLength(150).WithMessage("Ad soyad en fazla 150 karakter olabilir.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Şifre alanı boş olamaz.")
            .MinimumLength(8).WithMessage("Şifre en az 8 karakter olmalıdır.")
            .MaximumLength(128).WithMessage("Şifre en fazla 128 karakter olabilir.")
            .Matches("[A-Z]").WithMessage("Şifre en az bir büyük harf içermelidir.")
            .Matches("[a-z]").WithMessage("Şifre en az bir küçük harf içermelidir.")
            .Matches("[0-9]").WithMessage("Şifre en az bir rakam içermelidir.")
            .Matches(@"[^a-zA-Z0-9\s]").WithMessage("Şifre en az bir özel karakter içermelidir.");
    }
}

public sealed class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, RegisterUserResponse>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;

    public RegisterUserCommandHandler(IApplicationDbContext dbContext, IPasswordHasher passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    public async Task<RegisterUserResponse> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await EmailExistsAsync(email, cancellationToken))
        {
            throw new ConflictException("Bu e-posta adresi ile kayıtlı bir kullanıcı zaten mevcut.");
        }

        var user = User.Create(
            email,
            _passwordHasher.Hash(request.Password),
            request.FullName.Trim(),
            Domain.Enums.UserRole.User);

        _dbContext.Users.Add(user);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Eşzamanlı kayıtta benzersiz indeks (ux_users_email) ihlali → 409 Conflict; başka bir DB hatasıysa olduğu gibi yükselt.
            if (await EmailExistsAsync(email, cancellationToken))
            {
                throw new ConflictException("Bu e-posta adresi ile kayıtlı bir kullanıcı zaten mevcut.");
            }

            throw;
        }

        return new RegisterUserResponse(user.Id, user.Email, user.FullName, user.Role.ToString(), user.CreatedAt);
    }

    private Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken)
        => _dbContext.Users.AsNoTracking().AnyAsync(u => u.Email == email, cancellationToken);
}
