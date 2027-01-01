namespace DigitalWallet.Domain.Exceptions;

/// <summary>
/// Mevcut bir kaynakla çakışma durumunu (ör. mükerrer e-posta kaydı) ifade eder. HTTP 409 Conflict'e eşlenir.
/// </summary>
public sealed class ConflictException : DomainException
{
    public ConflictException(string message = "İstek mevcut bir kayıtla çakışıyor.")
        : base(message)
    {
    }
}
