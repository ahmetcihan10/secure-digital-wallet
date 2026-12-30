
using System;
using DigitalWallet.API.Logging;
using DigitalWallet.API.Middleware;
using DigitalWallet.Application.Common.Interfaces;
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

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddSingleton<ICorrelationContextAccessor, CorrelationContextAccessor>();
    builder.Services.AddOpenApi();

    var app = builder.Build();

    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseSerilogRequestLogging();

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