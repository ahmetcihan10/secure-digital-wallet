namespace DigitalWallet.Application.Common.Interfaces;

public interface ICorrelationContextAccessor
{
    string? CorrelationId { get; }
}