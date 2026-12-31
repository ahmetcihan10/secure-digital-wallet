using DigitalWallet.Domain.Common;

namespace DigitalWallet.Domain.Events;

public sealed record TransactionCompletedDomainEvent(
    Guid TransactionId,
    decimal Amount,
    string CurrencyCode,
    string CorrelationId) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();

    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}
