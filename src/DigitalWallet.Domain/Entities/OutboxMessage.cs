using DigitalWallet.Domain.Common;
using DigitalWallet.Domain.Exceptions;

namespace DigitalWallet.Domain.Entities;

public sealed class OutboxMessage
{
    public Guid Id { get; private set; }

    public string Type { get; private set; } = string.Empty;

    public string Payload { get; private set; } = string.Empty;

    public string CorrelationId { get; private set; } = string.Empty;

    public DateTime OccurredOn { get; private set; }

    public DateTime? ProcessedOn { get; private set; }

    public int RetryCount { get; private set; }

    public DateTime? NextRetryAt { get; private set; }

    public string? Error { get; private set; }

    // EF Core için
    private OutboxMessage()
    {
    }

    public static OutboxMessage Create(string type, string payload, string correlationId)
    {
        DomainGuard.AgainstNullOrWhiteSpace(type, "Mesaj tipi");
        DomainGuard.AgainstNullOrWhiteSpace(payload, "Mesaj içeriği");
        DomainGuard.AgainstNullOrWhiteSpace(correlationId, "Korelasyon kimliği");

        return new OutboxMessage
        {
            Id = Guid.CreateVersion7(),
            Type = type,
            Payload = payload,
            CorrelationId = correlationId,
            OccurredOn = DateTime.UtcNow,
            RetryCount = 0
        };
    }

    public void MarkProcessed(DateTime processedOn)
    {
        EnsureNotProcessed();

        ProcessedOn = processedOn;
        NextRetryAt = null;
        Error = null;
    }

    public void MarkFailed(string error, DateTime nextRetryAt)
    {
        EnsureNotProcessed();
        DomainGuard.AgainstNullOrWhiteSpace(error, "Hata mesajı");

        RetryCount++;
        Error = error;
        NextRetryAt = nextRetryAt;
    }

    private void EnsureNotProcessed()
    {
        if (ProcessedOn.HasValue)
        {
            throw new DomainException("Outbox mesajı zaten işlenmiş.");
        }
    }
}
