using DigitalWallet.Application;
using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Application.Diagnostics;
using FluentAssertions;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace DigitalWallet.Tests.Application;

public sealed class MediatRPipelineTests
{
    private static ISender CreateSender(string correlationId = "test-corr-id")
    {
        var services = new ServiceCollection();
        var correlationAccessorMock = new Mock<ICorrelationContextAccessor>();
        correlationAccessorMock.Setup(x => x.CorrelationId).Returns(correlationId);

        services.AddLogging();
        services.AddSingleton(correlationAccessorMock.Object);
        services.AddApplication();

        var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<ISender>();
    }

    [Fact]
    public async Task Send_ValidPipelineTestQuery_ShouldReturnExpectedResult()
    {
        // Arrange
        var sender = CreateSender();

        // Act
        var result = await sender.Send(new PipelineTestQuery("merhaba"));

        // Assert
        result.Should().Be("MediatR pipeline başarıyla çalıştı: merhaba");
    }

    [Fact]
    public async Task Send_ShortMessage_ShouldThrowValidationException()
    {
        // Arrange
        var sender = CreateSender();

        // Act
        Func<Task> act = async () => await sender.Send(new PipelineTestQuery("ab"));

        // Assert
        var exception = await act.Should().ThrowAsync<ValidationException>();
        exception.Which.Errors.Should().ContainSingle(e =>
            e.PropertyName == "Message" &&
            e.ErrorMessage == "Mesaj en az 3 karakter olmalıdır.");
    }

    [Fact]
    public async Task Send_EmptyMessage_ShouldThrowValidationException()
    {
        // Arrange
        var sender = CreateSender();

        // Act
        Func<Task> act = async () => await sender.Send(new PipelineTestQuery(string.Empty));

        // Assert
        var exception = await act.Should().ThrowAsync<ValidationException>();
        exception.Which.Errors.Should().Contain(e =>
            e.PropertyName == "Message" &&
            e.ErrorMessage == "Mesaj alanı boş olamaz.");
    }
}