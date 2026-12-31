using DigitalWallet.Domain.Common;
using DigitalWallet.Domain.Enums;

namespace DigitalWallet.Domain.Entities;

/// <summary>
/// Değiştirilemez (immutable) çift taraflı defter kaydı. Oluşturulduktan sonra güncellenemez.
/// </summary>
public sealed class LedgerEntry
{
    public Guid Id { get; private init; }

    public Guid TransactionId { get; private init; }

    public Guid WalletId { get; private init; }

    public LedgerEntryType EntryType { get; private init; }

    public decimal Amount { get; private init; }

    public decimal BalanceAfter { get; private init; }

    public DateTime CreatedAt { get; private init; }

    // EF Core için
    private LedgerEntry()
    {
    }

    public static LedgerEntry Create(
        Guid transactionId,
        Guid walletId,
        LedgerEntryType entryType,
        decimal amount,
        decimal balanceAfter)
    {
        DomainGuard.AgainstEmpty(transactionId, "İşlem kimliği");
        DomainGuard.AgainstEmpty(walletId, "Cüzdan kimliği");
        DomainGuard.AgainstUndefined(entryType, "Defter kaydı tipi");
        DomainGuard.AgainstNonPositive(amount, "Tutar");
        DomainGuard.AgainstExcessPrecision(amount, "Tutar");
        DomainGuard.AgainstExcessPrecision(balanceAfter, "İşlem sonrası bakiye");

        return new LedgerEntry
        {
            Id = Guid.CreateVersion7(),
            TransactionId = transactionId,
            WalletId = walletId,
            EntryType = entryType,
            Amount = amount,
            BalanceAfter = balanceAfter,
            CreatedAt = DateTime.UtcNow
        };
    }
}
