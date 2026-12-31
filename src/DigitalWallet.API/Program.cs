using System;
using System.Threading;
using DigitalWallet.API.Logging;
using DigitalWallet.API.Middleware;
using DigitalWallet.Application;
using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Application.Diagnostics;
using DigitalWallet.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("DigitalWallet.API başlatılıyor...");

    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddSerilog((services, loggerConfiguration) => loggerConfiguration
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.With<SensitiveDataMaskingEnricher>());

    builder.Services.AddApplication();
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddSingleton<ICorrelationContextAccessor, CorrelationContextAccessor>();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddProblemDetails();
    builder.Services.AddOpenApi();

    var app = builder.Build();

    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseSerilogRequestLogging();
    app.UseExceptionHandler();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();

        // H3.2.1 & H3.2.2 Doğrulama Uç Noktası (Yalnızca Development ortamında aktiftir)
        app.MapGet("/api/v1/diagnostics/log-test", (
            ILogger<Program> logger,
            ICorrelationContextAccessor correlationContextAccessor) =>
        {
            var samplePayload = new
            {
                Email = "test@digitalwallet.dev",
                Password = "SuperSecretPassword123!",
                RefreshToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9",
                Authorization = "Bearer secret-jwt-token"
            };

            logger.LogInformation(
                "Observability doğrulama logu oluşturuldu. Payload: {@Payload}, DirectToken: {Token}",
                samplePayload,
                "direct-secret-token");

            return Results.Ok(new
            {
                message = "Test logu üretildi. Seq panelini (http://localhost:5341) kontrol edin.",
                correlationId = correlationContextAccessor.CorrelationId
            });
        });

        // H3.2.3 Doğrulama Uç Noktası (Yalnızca Development ortamında aktiftir)
        app.MapGet("/api/v1/diagnostics/error-test", (HttpContext context) =>
        {
            var kind = context.Request.Query["kind"].ToString().ToLowerInvariant();

            return kind switch
            {
                "notfound" => throw new NotFoundException("Wallet", "w-100"),
                "forbidden" => throw new ForbiddenException(),
                "unauthorized" => throw new UnauthorizedException(),
                "conflict" => throw new ConcurrencyException(),
                "domain" => throw new DomainException("Yetersiz bakiye."),
                _ => throw new Exception("Yapay 500 sunucu hatası testi.")
            };
        });

        // H3.2.4 Doğrulama Uç Noktası (Yalnızca Development ortamında aktiftir)
        app.MapGet("/api/v1/diagnostics/pipeline-test", async (
            HttpContext context,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var message = context.Request.Query["message"].ToString();
            var result = await sender.Send(new PipelineTestQuery(message), cancellationToken);
            return Results.Ok(new { result });
        });
    }

    app.UseHttpsRedirection();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "DigitalWallet.API beklenmedik bir hata ile sonlandı.");
}
finally
{
    Log.CloseAndFlush();
}