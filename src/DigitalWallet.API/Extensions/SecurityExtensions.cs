namespace DigitalWallet.API.Extensions;

public static class SecurityExtensions
{
    public const string DefaultCorsPolicy = "DefaultCors";

    private static readonly string[] FallbackAllowedOrigins =
    [
        "http://localhost:5173",
        "http://localhost:3000"
    ];

    public static IServiceCollection AddAppCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var configuredOrigins = configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>();

        var allowedOrigins = configuredOrigins is { Length: > 0 }
            ? configuredOrigins
            : FallbackAllowedOrigins;

        services.AddCors(options =>
        {
            options.AddPolicy(DefaultCorsPolicy, policy =>
            {
                policy
                    .WithOrigins(allowedOrigins)
                    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
                    .WithHeaders("Authorization", "Content-Type", "X-Correlation-ID", "Idempotency-Key");
            });
        });

        return services;
    }
}
