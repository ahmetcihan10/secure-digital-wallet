namespace DigitalWallet.Domain.Exceptions;

public sealed class UnauthorizedException : DomainException
{
    public UnauthorizedException(string message = "Bu işlem için kimlik doğrulaması gereklidir.")
        : base(message)
    {
    }
}