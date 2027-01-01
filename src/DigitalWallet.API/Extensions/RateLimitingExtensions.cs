using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using DigitalWallet.Application.Common.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DigitalWallet.API.Extensions;

public static class RateLimitPolicies
{
    public const string Auth = "auth";
    public const string Api = "api";
}

public static class RateLimitingExtensions
{
    private const int DefaultAuthPermitLimit = 10;
    private const int DefaultAuthWindowSeconds = 60;
    private const int DefaultApiPermitLimit = 100;
    private const int DefaultApiWindowSeconds = 60;

    public static IServiceCollection AddAppRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection("RateLimiting");
        var authPermitLimit = section.GetValue<int?>("AuthPermitLimit") ?? DefaultAuthPermitLimit;
        var authWindowSeconds = section.GetValue<int?>("AuthWindowSeconds") ?? DefaultAuthWindowSeconds;
        var apiPermitLimit = section.GetValue<int?>("ApiPermitLimit") ?? DefaultApiPermitLimit;
        var apiWindowSeconds = section.GetValue<int?>("ApiWindowSeconds") ?? DefaultApiWindowSeconds;

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(RateLimitPolicies.Auth, httpContext =>
            {
                var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: $"auth:{clientIp}",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = authPermitLimit,
                        Window = TimeSpan.FromSeconds(authWindowSeconds),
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
                        PermitLimit = apiPermitLimit,
                        Window = TimeSpan.FromSeconds(apiWindowSeconds),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0,
                        AutoReplenishment = true
                    });
            });

            options.OnRejected = async (context, cancellationToken) =>
            {
                var retryAfterSeconds = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
                    ? Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))
                    : apiWindowSeconds;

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

                await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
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
