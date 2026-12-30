namespace DigitalWallet.Domain.Exceptions;

public sealed class ConcurrencyException : DomainException
{
    public ConcurrencyException(string message = "İşlem eşzamanlı bir değişiklik nedeniyle çakıştı. Lütfen tekrar deneyin.")
        : base(message)
    {
    }
}