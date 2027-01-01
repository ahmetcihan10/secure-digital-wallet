using System.Security.Cryptography;
using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Domain.Entities;
using DigitalWallet.Domain.Exceptions;
using DigitalWallet.Domain.ValueObjects;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalWallet.Application.Features.Wallets;

public sealed record CreateWalletCommand(string Currency) : IRequest<WalletResponse>;

public sealed class CreateWalletCommandValidator : AbstractValidator<CreateWalletCommand>
{
    private static readonly HashSet<string> SupportedCodes =
        Currency.Supported.Select(c => c.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);

    public CreateWalletCommandValidator()
    {
        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Para birimi alanı boş olamaz.")
            .Must(code => !string.IsNullOrWhiteSpace(code) && SupportedCodes.Contains(code.Trim()))
            .WithMessage("Desteklenen para birimleri: TRY, USD, EUR.");
    }
}

public sealed class CreateWalletCommandHandler : IRequestHandler<CreateWalletCommand, WalletResponse>
{
    private const string AlphanumericChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    private const int WalletNumberSuffixLength = 12;

    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public CreateWalletCommandHandler(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task<WalletResponse> Handle(CreateWalletCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException();

        var currency = Currency.From(request.Currency);

        var alreadyExists = await _dbContext.Wallets
            .AsNoTracking()
            .AnyAsync(
                w => w.UserId == userId && !w.IsSystemWallet && w.Currency == currency,
                cancellationToken);

        if (alreadyExists)
        {
            throw new ConflictException($"Bu kullanıcının {currency.Code} para biriminde zaten bir cüzdanı mevcut.");
        }

        var walletNumber = await GenerateUniqueWalletNumberAsync(currency.Code, cancellationToken);
        var wallet = Wallet.Create(userId, walletNumber, currency);

        _dbContext.Wallets.Add(wallet);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return WalletResponse.From(wallet);
    }

    private async Task<string> GenerateUniqueWalletNumberAsync(string currencyCode, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var suffix = RandomNumberGenerator.GetString(AlphanumericChars, WalletNumberSuffixLength);
            var candidate = $"DW-{currencyCode}-{suffix}";

            var exists = await _dbContext.Wallets
                .AsNoTracking()
                .AnyAsync(w => w.WalletNumber == candidate, cancellationToken);

            if (!exists)
            {
                return candidate;
            }
        }

        throw new DomainException("Benzersiz cüzdan numarası üretilemedi. Lütfen tekrar deneyin.");
    }
}
