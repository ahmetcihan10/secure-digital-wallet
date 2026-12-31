using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using DigitalWallet.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DigitalWallet.Application.Common.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const int SlowRequestThresholdMs = 500;

    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;
    private readonly ICorrelationContextAccessor _correlationContextAccessor;

    public LoggingBehavior(
        ILogger<LoggingBehavior<TRequest, TResponse>> logger,
        ICorrelationContextAccessor correlationContextAccessor)
    {
        _logger = logger;
        _correlationContextAccessor = correlationContextAccessor;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var correlationId = _correlationContextAccessor.CorrelationId;

        _logger.LogInformation(
            "MediatR isteği başlatıldı: {RequestName}, CorrelationId: {CorrelationId}",
            requestName,
            correlationId);

        var stopwatch = Stopwatch.StartNew();

        try
        {
            var response = await next();
            stopwatch.Stop();

            if (stopwatch.ElapsedMilliseconds > SlowRequestThresholdMs)
            {
                _logger.LogWarning(
                    "Yavaş MediatR isteği tespit edildi: {RequestName} ({ElapsedMilliseconds} ms), CorrelationId: {CorrelationId}",
                    requestName,
                    stopwatch.ElapsedMilliseconds,
                    correlationId);
            }
            else
            {
                _logger.LogInformation(
                    "MediatR isteği tamamlandı: {RequestName} ({ElapsedMilliseconds} ms), CorrelationId: {CorrelationId}",
                    requestName,
                    stopwatch.ElapsedMilliseconds,
                    correlationId);
            }

            return response;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "MediatR isteği hata ile sonlandı: {RequestName} ({ElapsedMilliseconds} ms), CorrelationId: {CorrelationId}",
                requestName,
                stopwatch.ElapsedMilliseconds,
                correlationId);
            throw;
        }
    }
}