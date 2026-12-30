namespace DigitalWallet.Domain.Exceptions;

public sealed class ForbiddenException : DomainException
{
    public ForbiddenException(string message = "Bu işlemi gerçekleştirmek için yetkiniz bulunmamaktadır.")
        : base(message)
    {
    }
}
