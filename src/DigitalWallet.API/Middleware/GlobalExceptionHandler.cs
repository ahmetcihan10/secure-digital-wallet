using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace DigitalWallet.API.Middleware;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly ICorrelationContextAccessor _correlationContextAccessor;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        ICorrelationContextAccessor correlationContextAccessor)
    {
        _logger = logger;
        _correlationContextAccessor = correlationContextAccessor;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var correlationId = _correlationContextAccessor.CorrelationId ?? httpContext.TraceIdentifier;

        var (statusCode, title, detail, errors) = MapException(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Beklenmedik sunucu hatası oluştu. StatusCode: {StatusCode}, Path: {Path}, CorrelationId: {CorrelationId}",
                statusCode,
                httpContext.Request.Path,
                correlationId);
        }
        else
        {
            _logger.LogWarning(
                exception,
                "İstemci veya iş kuralı hatası oluştu. StatusCode: {StatusCode}, Path: {Path}, CorrelationId: {CorrelationId}",
                statusCode,
                httpContext.Request.Path,
                correlationId);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        problemDetails.Extensions["correlationId"] = correlationId;
        problemDetails.Extensions["timestamp"] = DateTimeOffset.UtcNow;

        if (errors is not null)
        {
            problemDetails.Extensions["errors"] = errors;
        }

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/problem+json";

        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: cancellationToken);

        return true;
    }

    private static (int StatusCode, string Title, string Detail, IDictionary<string, string[]>? Errors) MapException(Exception exception)
    {
        return exception switch
        {
            ValidationException validationException => (
                StatusCodes.Status400BadRequest,
                "Doğrulama Hatası",
                "Gönderilen istek verilerinde bir veya daha fazla doğrulama hatası var.",
                validationException.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())
            ),
            UnauthorizedException unauthorizedException => (
                StatusCodes.Status401Unauthorized,
                "Kimlik Doğrulama Hatası",
                unauthorizedException.Message,
                null
            ),
            ForbiddenException forbiddenException => (
                StatusCodes.Status403Forbidden,
                "Yetkisiz Erişim",
                forbiddenException.Message,
                null
            ),
            NotFoundException notFoundException => (
                StatusCodes.Status404NotFound,
                "Kayıt Bulunamadı",
                notFoundException.Message,
                null
            ),
            ConcurrencyException concurrencyException => (
                StatusCodes.Status409Conflict,
                "Eşzamanlı İşlem Çakışması",
                concurrencyException.Message,
                null
            ),
            ConflictException conflictException => (
                StatusCodes.Status409Conflict,
                "Çakışma",
                conflictException.Message,
                null
            ),
            DomainException domainException => (
                StatusCodes.Status400BadRequest,
                "İş Kuralı Hatası",
                domainException.Message,
                null
            ),
            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "Kimlik Doğrulama Hatası",
                "Bu işlem için kimlik doğrulaması gereklidir.",
                null
            ),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Sunucu Hatası",
                "İşleminiz sırasında beklenmedik bir hata oluştu. Lütfen destek ekibiyle correlationId bilgisini paylaşın.",
                null
            )
        };
    }
}