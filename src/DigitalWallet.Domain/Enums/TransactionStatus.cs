namespace DigitalWallet.Domain.Enums;

public enum TransactionStatus
{
    Pending = 1,
    Completed = 2,
    Failed = 3,
    Rejected = 4,
    PendingReview = 5
}
