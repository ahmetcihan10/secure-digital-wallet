using DigitalWallet.Domain.Common;
using DigitalWallet.Domain.Enums;
using DigitalWallet.Domain.Exceptions;
using DigitalWallet.Domain.ValueObjects;

namespace DigitalWallet.Domain.Entities;

public sealed class Wallet : BaseEntity, IAggregateRoot
{
    public Guid UserId { get; private set; }

    public string WalletNumber { get; private set; } = string.Empty;

    public Currency Currency { get; private set; } = null!;

    public decimal Balance { get; private set; }

    public WalletStatus Status { get; private set; }

    public bool IsSystemWallet { get; private set; }

    /// <summary>PostgreSQL <c>xmin</c> eşzamanlılık token'ı ile eşlenir.</summary>
    public uint RowVersion { get; private set; }

    // EF Core için
    private Wallet()
    {
    }

    private Wallet(Guid? id) : base(id)
    {
    }

    public static Wallet Create(Guid userId, string walletNumber, Currency currency, Guid? id = null)
        => CreateInternal(userId, walletNumber, currency, isSystemWallet: false, id);

    public static Wallet CreateSystemWallet(Guid userId, string walletNumber, Currency currency, Guid? id = null)
        => CreateInternal(userId, walletNumber, currency, isSystemWallet: true, id);

    private static Wallet CreateInternal(
        Guid userId,
        string walletNumber,
        Currency currency,
        bool isSystemWallet,
        Guid? id)
    {
        DomainGuard.AgainstEmpty(userId, "Kullanıcı kimliği");
        DomainGuard.AgainstNullOrWhiteSpace(walletNumber, "Cüzdan numarası");

        if (currency is null)
        {
            throw new DomainException("Para birimi belirtilmelidir.");
        }

        return new Wallet(id)
        {
            UserId = userId,
            WalletNumber = walletNumber.Trim(),
            Currency = currency,
            Balance = 0m,
            Status = WalletStatus.Active,
            IsSystemWallet = isSystemWallet
        };
    }

    public void Credit(Money amount)
    {
        EnsureCanMoveFunds(amount);

        Balance += amount.Amount;
        Touch();
    }

    public void Debit(Money amount)
    {
        EnsureCanMoveFunds(amount);

        if (!IsSystemWallet && Balance < amount.Amount)
        {
            throw new DomainException("Yetersiz bakiye.");
        }

        Balance -= amount.Amount;
        Touch();
    }

    public void Freeze()
    {
        if (IsSystemWallet)
        {
            throw new DomainException("Sistem cüzdanı dondurulamaz.");
        }

        if (Status == WalletStatus.Closed)
        {
            throw new DomainException("Kapatılmış cüzdan dondurulamaz.");
        }

        Status = WalletStatus.Frozen;
        Touch();
    }

    public void Activate()
    {
        if (Status == WalletStatus.Closed)
        {
            throw new DomainException("Kapatılmış cüzdan yeniden aktifleştirilemez.");
        }

        Status = WalletStatus.Active;
        Touch();
    }

    private void EnsureCanMoveFunds(Money amount)
    {
        if (amount is null)
        {
            throw new DomainException("Tutar belirtilmelidir.");
        }

        if (Status != WalletStatus.Active)
        {
            throw new DomainException($"Cüzdan aktif değil (durum: {Status}).");
        }

        if (amount.Currency != Currency)
        {
            throw new DomainException(
                $"Para birimi uyuşmazlığı: cüzdan {Currency}, işlem {amount.Currency}.");
        }

        if (amount.Amount <= 0)
        {
            throw new DomainException("Tutar sıfırdan büyük olmalıdır.");
        }
    }
}
