using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using DigitalWallet.Application.Common.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace DigitalWallet.API.Extensions;

public static class RateLimitPolicies
{
    public const string Auth = "auth";
    public const string Api = "api";
}

public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public int AuthPermitLimit { get; set; } = 10;

    public int AuthWindowSeconds { get; set; } = 60;

    public int ApiPermitLimit { get; set; } = 100;

    public int ApiWindowSeconds { get; set; } = 60;
}

public static class RateLimitingExtensions
{
    public static IServiceCollection AddAppRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<RateLimitingOptions>()
            .Bind(configuration.GetSection(RateLimitingOptions.SectionName));

        services.AddRateLimiter();

        // Ayarları IOptions üzerinden tembel okuyarak test (ConfigureAppConfiguration) override'larını destekler.
        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitingOptions>>((options, rateLimitOptions) =>
            {
                var settings = rateLimitOptions.Value;

                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.AddPolicy(RateLimitPolicies.Auth, httpContext =>
                {
                    var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: $"auth:{clientIp}",
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = settings.AuthPermitLimit,
                            Window = TimeSpan.FromSeconds(settings.AuthWindowSeconds),
                            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                            QueueLimit = 0,
                            AutoReplenishment = true
                        });
                });

                options.AddPolicy(RateLimitPolicies.Api, httpContext =>
                {
                    var partitionKey = ResolveApiPartitionKey(httpContext);
                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: partitionKey,
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = settings.ApiPermitLimit,
                            Window = TimeSpan.FromSeconds(settings.ApiWindowSeconds),
                            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                            QueueLimit = 0,
                            AutoReplenishment = true
                        });
                });

                options.OnRejected = async (context, cancellationToken) =>
                {
                    var retryAfterSeconds = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
                        ? Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))
                        : settings.ApiWindowSeconds;

                    var httpContext = context.HttpContext;
                    var correlationId = httpContext.RequestServices
                        .GetService<ICorrelationContextAccessor>()?.CorrelationId
                        ?? httpContext.TraceIdentifier;

                    httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    httpContext.Response.ContentType = "application/problem+json";
                    httpContext.Response.Headers.RetryAfter = retryAfterSeconds.ToString(CultureInfo.InvariantCulture);

                    var problemDetails = new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Çok Fazla İstek",
                        Detail = $"İstek hız sınırını aştınız. Lütfen {retryAfterSeconds} saniye sonra tekrar deneyin.",
                        Instance = httpContext.Request.Path
                    };

                    problemDetails.Extensions["correlationId"] = correlationId;
                    problemDetails.Extensions["timestamp"] = DateTimeOffset.UtcNow;

                    await httpContext.Response.WriteAsJsonAsync(
                        problemDetails,
                        options: null,
                        contentType: "application/problem+json",
                        cancellationToken: cancellationToken);
                };
            });

        return services;
    }

    private static string ResolveApiPartitionKey(HttpContext httpContext)
    {
        if (httpContext.User.Identity?.IsAuthenticated == true)
        {
            var userId = httpContext.User.FindFirst("sub")?.Value
                ?? httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!string.IsNullOrWhiteSpace(userId))
            {
                return $"api:user:{userId}";
            }
        }

        var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return $"api:ip:{clientIp}";
    }
}
