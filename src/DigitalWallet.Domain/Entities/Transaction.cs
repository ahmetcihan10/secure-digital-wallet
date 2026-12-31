using DigitalWallet.Domain.Common;
using DigitalWallet.Domain.Enums;
using DigitalWallet.Domain.Events;
using DigitalWallet.Domain.Exceptions;
using DigitalWallet.Domain.ValueObjects;

namespace DigitalWallet.Domain.Entities;

public sealed class Transaction : BaseEntity, IAggregateRoot
{
    private readonly List<LedgerEntry> _ledgerEntries = [];

    public Guid IdempotencyKey { get; private set; }

    public Guid? SourceWalletId { get; private set; }

    public Guid? TargetWalletId { get; private set; }

    public decimal Amount { get; private set; }

    public Currency Currency { get; private set; } = null!;

    public TransactionType Type { get; private set; }

    public TransactionStatus Status { get; private set; }

    public string? Description { get; private set; }

    public decimal? FraudScore { get; private set; }

    public string CorrelationId { get; private set; } = string.Empty;

    public IReadOnlyCollection<LedgerEntry> LedgerEntries => _ledgerEntries.AsReadOnly();

    // EF Core için
    private Transaction()
    {
    }

    private Transaction(Guid? id) : base(id)
    {
    }

    public static Transaction CreateDeposit(
        Guid idempotencyKey,
        Guid targetWalletId,
        Money amount,
        string correlationId,
        string? description = null,
        Guid? id = null)
    {
        DomainGuard.AgainstEmpty(targetWalletId, "Hedef cüzdan kimliği");

        return CreateInternal(
            TransactionType.Deposit, idempotencyKey, null, targetWalletId, amount, correlationId, description, id);
    }

    public static Transaction CreateWithdraw(
        Guid idempotencyKey,
        Guid sourceWalletId,
        Money amount,
        string correlationId,
        string? description = null,
        Guid? id = null)
    {
        DomainGuard.AgainstEmpty(sourceWalletId, "Kaynak cüzdan kimliği");

        return CreateInternal(
            TransactionType.Withdraw, idempotencyKey, sourceWalletId, null, amount, correlationId, description, id);
    }

    public static Transaction CreateTransfer(
        Guid idempotencyKey,
        Guid sourceWalletId,
        Guid targetWalletId,
        Money amount,
        string correlationId,
        string? description = null,
        Guid? id = null)
    {
        DomainGuard.AgainstEmpty(sourceWalletId, "Kaynak cüzdan kimliği");
        DomainGuard.AgainstEmpty(targetWalletId, "Hedef cüzdan kimliği");

        if (sourceWalletId == targetWalletId)
        {
            throw new DomainException("Kaynak ve hedef cüzdan aynı olamaz.");
        }

        return CreateInternal(
            TransactionType.Transfer, idempotencyKey, sourceWalletId, targetWalletId, amount, correlationId, description, id);
    }

    private static Transaction CreateInternal(
        TransactionType type,
        Guid idempotencyKey,
        Guid? sourceWalletId,
        Guid? targetWalletId,
        Money amount,
        string correlationId,
        string? description,
        Guid? id)
    {
        DomainGuard.AgainstEmpty(idempotencyKey, "Idempotency anahtarı");
        DomainGuard.AgainstNullOrWhiteSpace(correlationId, "Korelasyon kimliği");

        if (amount is null)
        {
            throw new DomainException("Tutar belirtilmelidir.");
        }

        DomainGuard.AgainstNonPositive(amount.Amount, "Tutar");
        DomainGuard.AgainstExcessPrecision(amount.Amount, "Tutar");

        return new Transaction(id)
        {
            Type = type,
            IdempotencyKey = idempotencyKey,
            SourceWalletId = sourceWalletId,
            TargetWalletId = targetWalletId,
            Amount = amount.Amount,
            Currency = amount.Currency,
            CorrelationId = correlationId.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            Status = TransactionStatus.Pending
        };
    }

    public void SetFraudScore(decimal fraudScore)
    {
        DomainGuard.AgainstOutOfUnitRange(fraudScore, "Fraud skoru");
        EnsureStatus("Fraud skoru atanamaz", TransactionStatus.Pending, TransactionStatus.PendingReview);

        FraudScore = fraudScore;
        Touch();
    }

    public void MarkCompleted()
    {
        EnsureStatus("İşlem tamamlanamaz", TransactionStatus.Pending, TransactionStatus.PendingReview);

        Status = TransactionStatus.Completed;
        Touch();
        AddDomainEvent(new TransactionCompletedDomainEvent(Id, Amount, Currency.Code, CorrelationId));
    }

    public void MarkFailed()
    {
        EnsureStatus("İşlem başarısız olarak işaretlenemez", TransactionStatus.Pending);

        Status = TransactionStatus.Failed;
        Touch();
    }

    public void MarkPendingReview(decimal fraudScore)
    {
        DomainGuard.AgainstOutOfUnitRange(fraudScore, "Fraud skoru");
        EnsureStatus("İşlem incelemeye alınamaz", TransactionStatus.Pending);

        FraudScore = fraudScore;
        Status = TransactionStatus.PendingReview;
        Touch();
    }

    public void MarkRejected(decimal fraudScore)
    {
        DomainGuard.AgainstOutOfUnitRange(fraudScore, "Fraud skoru");
        EnsureStatus("İşlem reddedilemez", TransactionStatus.Pending, TransactionStatus.PendingReview);

        FraudScore = fraudScore;
        Status = TransactionStatus.Rejected;
        Touch();
        AddDomainEvent(new TransactionRejectedDomainEvent(Id, Amount, Currency.Code, CorrelationId));
    }

    public void AddLedgerEntry(LedgerEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.TransactionId != Id)
        {
            throw new DomainException("Defter kaydı bu işleme ait değil.");
        }

        _ledgerEntries.Add(entry);
    }

    private void EnsureStatus(string action, params TransactionStatus[] allowed)
    {
        if (!allowed.Contains(Status))
        {
            throw new DomainException($"{action}: geçersiz durum geçişi (mevcut durum: {Status}).");
        }
    }
}
