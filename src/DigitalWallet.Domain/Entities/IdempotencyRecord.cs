using DigitalWallet.Domain.Common;
using DigitalWallet.Domain.Enums;
using DigitalWallet.Domain.Exceptions;

namespace DigitalWallet.Domain.Entities;

public sealed class IdempotencyRecord
{
    public Guid Key { get; private set; }

    public Guid UserId { get; private set; }

    public string RequestHash { get; private set; } = string.Empty;

    public IdempotencyStatus Status { get; private set; }

    public int? ResponseStatusCode { get; private set; }

    public string? ResponseBody { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime ExpiresAt { get; private set; }

    // EF Core için
    private IdempotencyRecord()
    {
    }

    public static IdempotencyRecord CreateInProgress(Guid key, Guid userId, string requestHash, TimeSpan ttl)
    {
        DomainGuard.AgainstEmpty(key, "Idempotency anahtarı");
        DomainGuard.AgainstEmpty(userId, "Kullanıcı kimliği");
        DomainGuard.AgainstNullOrWhiteSpace(requestHash, "İstek özeti");

        if (ttl <= TimeSpan.Zero)
        {
            throw new DomainException("Idempotency kaydının geçerlilik süresi pozitif olmalıdır.");
        }

        var now = DateTime.UtcNow;

        return new IdempotencyRecord
        {
            Key = key,
            UserId = userId,
            RequestHash = requestHash,
            Status = IdempotencyStatus.InProgress,
            CreatedAt = now,
            ExpiresAt = now.Add(ttl)
        };
    }

    public void Complete(int statusCode, string responseBody)
        => Finish(IdempotencyStatus.Completed, statusCode, responseBody);

    public void Fail(int statusCode, string responseBody)
        => Finish(IdempotencyStatus.Failed, statusCode, responseBody);

    private void Finish(IdempotencyStatus newStatus, int statusCode, string responseBody)
    {
        if (Status != IdempotencyStatus.InProgress)
        {
            throw new DomainException($"Idempotency kaydı zaten sonuçlanmış (durum: {Status}).");
        }

        if (statusCode is < 100 or > 599)
        {
            throw new DomainException($"Geçersiz HTTP durum kodu: {statusCode}.");
        }

        ArgumentNullException.ThrowIfNull(responseBody);

        Status = newStatus;
        ResponseStatusCode = statusCode;
        ResponseBody = responseBody;
    }
}
