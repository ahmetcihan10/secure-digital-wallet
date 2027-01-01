using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using DigitalWallet.API.HealthChecks;
using DigitalWallet.API.Authorization;
using DigitalWallet.API.Extensions;
using DigitalWallet.API.Services;
using DigitalWallet.API.Logging;
using DigitalWallet.API.Middleware;
using DigitalWallet.Application;
using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Application.Diagnostics;
using DigitalWallet.Domain.Exceptions;
using DigitalWallet.Infrastructure;
using DigitalWallet.Infrastructure.Persistence.Seed;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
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
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
    // Zorunlu alan doğrulamasını FluentValidation (ValidationBehavior) yapar; böylece hata yanıtı biçimi tek tip kalır.
    builder.Services.AddControllers(options =>
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);
    builder.Services.AddJwtAuthentication();
    builder.Services.AddAuthorization(AuthorizationPolicies.Configure);
    builder.Services.AddAppRateLimiting(builder.Configuration);
    builder.Services.AddAppCors(builder.Configuration);
    builder.Services.AddSingleton<ICorrelationContextAccessor, CorrelationContextAccessor>();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddProblemDetails();
    builder.Services.AddOpenApi();

    var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection");
    var healthChecksBuilder = builder.Services.AddHealthChecks()
        .AddCheck<RabbitMqHealthCheck>("rabbitmq", tags: ["ready"]);

    if (!string.IsNullOrWhiteSpace(defaultConnection))
    {
        healthChecksBuilder.AddNpgSql(defaultConnection, name: "postgresql", tags: ["ready"]);
    }

    var app = builder.Build();

    if (app.Environment.IsDevelopment())
    {
        // H3.3.5 Idempotent seed: Admin kullanıcısı + SYS-SETTLEMENT-TRY sistem cüzdanı (yalnızca Development)
        await using var seedScope = app.Services.CreateAsyncScope();
        var seeder = seedScope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();
    }

    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseSerilogRequestLogging();
    app.UseExceptionHandler();
    app.UseMiddleware<SecurityHeadersMiddleware>();
    app.UseCors(SecurityExtensions.DefaultCorsPolicy);
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseRateLimiter();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/openapi/v1.json", "DigitalWallet API v1");
            options.RoutePrefix = "swagger";
        });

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

    app.MapControllers();

    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = async (context, report) =>
        {
            context.Response.ContentType = "application/json; charset=utf-8";

            var response = new
            {
                status = report.Status.ToString(),
                totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 2),
                checks = report.Entries.Select(entry => new
                {
                    name = entry.Key,
                    status = entry.Value.Status.ToString(),
                    durationMs = Math.Round(entry.Value.Duration.TotalMilliseconds, 2),
                    description = entry.Value.Description
                })
            };

            await context.Response.WriteAsync(
                JsonSerializer.Serialize(response, new JsonSerializerOptions { WriteIndented = true }));
        }
    });

    app.UseHttpsRedirection();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "DigitalWallet.API beklenmedik bir hata ile sonlandı.");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program;