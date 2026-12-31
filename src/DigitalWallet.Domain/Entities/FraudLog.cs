using DigitalWallet.Domain.Common;
using DigitalWallet.Domain.Enums;

namespace DigitalWallet.Domain.Entities;

public sealed class FraudLog
{
    public Guid Id { get; private set; }

    public Guid TransactionId { get; private set; }

    public decimal RiskScore { get; private set; }

    public FraudDecision Decision { get; private set; }

    public string ModelVersion { get; private set; } = string.Empty;

    public string FeaturesSnapshot { get; private set; } = string.Empty;

    public bool IsFallback { get; private set; }

    public DateTime CreatedAt { get; private set; }

    // EF Core için
    private FraudLog()
    {
    }

    public static FraudLog Create(
        Guid transactionId,
        decimal riskScore,
        FraudDecision decision,
        string modelVersion,
        string featuresSnapshot,
        bool isFallback)
    {
        DomainGuard.AgainstEmpty(transactionId, "İşlem kimliği");
        DomainGuard.AgainstOutOfUnitRange(riskScore, "Risk skoru");
        DomainGuard.AgainstUndefined(decision, "Fraud kararı");
        DomainGuard.AgainstNullOrWhiteSpace(modelVersion, "Model sürümü");
        DomainGuard.AgainstNullOrWhiteSpace(featuresSnapshot, "Özellik anlık görüntüsü");

        return new FraudLog
        {
            Id = Guid.CreateVersion7(),
            TransactionId = transactionId,
            RiskScore = riskScore,
            Decision = decision,
            ModelVersion = modelVersion,
            FeaturesSnapshot = featuresSnapshot,
            IsFallback = isFallback,
            CreatedAt = DateTime.UtcNow
        };
    }
}
