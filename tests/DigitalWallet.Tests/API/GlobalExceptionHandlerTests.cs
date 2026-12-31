using System.Text.Json;
using DigitalWallet.API.Middleware;
using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Domain.Exceptions;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace DigitalWallet.Tests.API;

public sealed class GlobalExceptionHandlerTests
{
    private static (GlobalExceptionHandler Handler, DefaultHttpContext Context) CreateSut(
        string correlationId = "corr-test-123")
    {
        var loggerMock = new Mock<ILogger<GlobalExceptionHandler>>();
        var correlationAccessorMock = new Mock<ICorrelationContextAccessor>();
        correlationAccessorMock.Setup(x => x.CorrelationId).Returns(correlationId);

        var handler = new GlobalExceptionHandler(loggerMock.Object, correlationAccessorMock.Object);

        var context = new DefaultHttpContext();
        context.Request.Path = "/api/v1/test";
        context.Response.Body = new MemoryStream();

        return (handler, context);
    }

    private static async Task<JsonDocument> ReadResponseJsonAsync(DefaultHttpContext context)
    {
        context.Response.Body.Position = 0;
        return await JsonDocument.ParseAsync(context.Response.Body);
    }

    [Fact]
    public async Task TryHandleAsync_ValidationException_ShouldReturn400WithFieldErrors()
    {
        // Arrange
        var (handler, context) = CreateSut("corr-val-001");
        var exception = new ValidationException(
        [
            new ValidationFailure("Message", "Mesaj en az 3 karakter olmalıdır.")
        ]);

        // Act
        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        // Assert
        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);

        using var json = await ReadResponseJsonAsync(context);
        var root = json.RootElement;
        root.GetProperty("status").GetInt32().Should().Be(400);
        root.GetProperty("title").GetString().Should().Be("Doğrulama Hatası");
        root.GetProperty("correlationId").GetString().Should().Be("corr-val-001");
        root.GetProperty("errors").GetProperty("Message")[0].GetString()
            .Should().Be("Mesaj en az 3 karakter olmalıdır.");
    }

    [Fact]
    public async Task TryHandleAsync_NotFoundException_ShouldReturn404()
    {
        // Arrange
        var (handler, context) = CreateSut("corr-404");
        var exception = new NotFoundException("Wallet", "w-100");

        // Act
        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        // Assert
        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status404NotFound);

        using var json = await ReadResponseJsonAsync(context);
        var root = json.RootElement;
        root.GetProperty("status").GetInt32().Should().Be(404);
        root.GetProperty("title").GetString().Should().Be("Kayıt Bulunamadı");
        root.GetProperty("correlationId").GetString().Should().Be("corr-404");
    }

    [Fact]
    public async Task TryHandleAsync_ConcurrencyException_ShouldReturn409()
    {
        // Arrange
        var (handler, context) = CreateSut("corr-409");
        var exception = new ConcurrencyException();

        // Act
        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        // Assert
        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status409Conflict);

        using var json = await ReadResponseJsonAsync(context);
        json.RootElement.GetProperty("title").GetString().Should().Be("Eşzamanlı İşlem Çakışması");
    }

    [Fact]
    public async Task TryHandleAsync_DomainException_ShouldReturn400WithMessage()
    {
        // Arrange
        var (handler, context) = CreateSut("corr-domain");
        var exception = new DomainException("Yetersiz bakiye.");

        // Act
        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        // Assert
        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);

        using var json = await ReadResponseJsonAsync(context);
        var root = json.RootElement;
        root.GetProperty("title").GetString().Should().Be("İş Kuralı Hatası");
        root.GetProperty("detail").GetString().Should().Be("Yetersiz bakiye.");
    }

    [Fact]
    public async Task TryHandleAsync_UnhandledException_ShouldReturn500WithoutLeakingInternalMessage()
    {
        // Arrange
        var (handler, context) = CreateSut("corr-500");
        var exception = new InvalidOperationException("Gizli veritabanı bağlantı detayı");

        // Act
        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        // Assert
        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);

        using var json = await ReadResponseJsonAsync(context);
        var root = json.RootElement;
        root.GetProperty("status").GetInt32().Should().Be(500);
        root.GetProperty("title").GetString().Should().Be("Sunucu Hatası");
        root.GetProperty("detail").GetString().Should().NotContain("Gizli veritabanı");
        root.GetProperty("correlationId").GetString().Should().Be("corr-500");
    }
}