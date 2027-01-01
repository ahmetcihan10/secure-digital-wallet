using DigitalWallet.Domain.Entities;

namespace DigitalWallet.Application.Features.Wallets;

public sealed record WalletResponse(
    Guid Id,
    Guid UserId,
    string WalletNumber,
    string Currency,
    decimal Balance,
    string Status,
    bool IsSystemWallet,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    internal static WalletResponse From(Wallet wallet) => new(
        wallet.Id,
        wallet.UserId,
        wallet.WalletNumber,
        wallet.Currency.Code,
        wallet.Balance,
        wallet.Status.ToString(),
        wallet.IsSystemWallet,
        wallet.CreatedAt,
        wallet.UpdatedAt);
}
