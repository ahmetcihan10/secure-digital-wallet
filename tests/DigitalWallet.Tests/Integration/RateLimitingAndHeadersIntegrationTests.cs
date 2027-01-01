using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DigitalWallet.Application.Features.Auth;
using FluentAssertions;
using Microsoft.Extensions.Configuration;

namespace DigitalWallet.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
public sealed class RateLimitingAndHeadersIntegrationTests
{
    private readonly CustomWebApplicationFactory _factory;

    public RateLimitingAndHeadersIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task AuthLogin_ExceedingPermitLimit_ShouldReturn429WithRetryAfterAndProblemDetails()
    {
        using var restrictedFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["RateLimiting:AuthPermitLimit"] = "2",
                    ["RateLimiting:AuthWindowSeconds"] = "60"
                });
            });
        });

        using var client = restrictedFactory.CreateClient();
        var loginPayload = new LoginCommand("ratelimit@test.digitalwallet.dev", "Wrong!Password1");

        var first = await client.PostAsJsonAsync("/api/v1/auth/login", loginPayload);
        var second = await client.PostAsJsonAsync("/api/v1/auth/login", loginPayload);
        var third = await client.PostAsJsonAsync("/api/v1/auth/login", loginPayload);

        first.StatusCode.Should().NotBe(HttpStatusCode.TooManyRequests);
        second.StatusCode.Should().NotBe(HttpStatusCode.TooManyRequests);

        third.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        third.Headers.TryGetValues("Retry-After", out var retryAfterValues).Should().BeTrue();
        retryAfterValues.Should().ContainSingle(v => int.Parse(v) >= 1);
        third.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var doc = JsonDocument.Parse(await third.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("status").GetInt32().Should().Be(429);
        doc.RootElement.GetProperty("title").GetString().Should().Be("Çok Fazla İstek");
        doc.RootElement.GetProperty("correlationId").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task ApiResponse_ShouldIncludeAllSecurityHeadersAndCorrelationId()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/wallets");

        response.Headers.GetValues("X-Content-Type-Options").Should().ContainSingle("nosniff");
        response.Headers.GetValues("X-Frame-Options").Should().ContainSingle("DENY");
        response.Headers.GetValues("Referrer-Policy").Should().ContainSingle("no-referrer");
        response.Headers.GetValues("Permissions-Policy").Should().ContainSingle("geolocation=(), microphone=(), camera=()");
        response.Headers.GetValues("Content-Security-Policy")
            .Should().ContainSingle("default-src 'none'; frame-ancestors 'none'");
        response.Headers.TryGetValues("X-Correlation-ID", out var correlationIds).Should().BeTrue();
        correlationIds.Should().ContainSingle(v => !string.IsNullOrWhiteSpace(v));
    }
}
