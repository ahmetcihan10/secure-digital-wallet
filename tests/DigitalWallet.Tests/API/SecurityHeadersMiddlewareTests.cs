using DigitalWallet.API.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Http;

namespace DigitalWallet.Tests.API;

public sealed class SecurityHeadersMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_ApiPath_ShouldSetAllSecurityHeadersIncludingCsp()
    {
        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask);
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/v1/wallets";

        await middleware.InvokeAsync(context);

        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"].ToString().Should().Be("nosniff");
        headers["X-Frame-Options"].ToString().Should().Be("DENY");
        headers["Referrer-Policy"].ToString().Should().Be("no-referrer");
        headers["Permissions-Policy"].ToString().Should().Be("geolocation=(), microphone=(), camera=()");
        headers["Content-Security-Policy"].ToString().Should().Be("default-src 'none'; frame-ancestors 'none'");
    }

    [Theory]
    [InlineData("/swagger")]
    [InlineData("/swagger/index.html")]
    [InlineData("/openapi/v1.json")]
    public async Task InvokeAsync_SwaggerAndOpenApiPaths_ShouldSkipStrictCspWhileKeepingOtherSecurityHeaders(string path)
    {
        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask);
        var context = new DefaultHttpContext();
        context.Request.Path = path;

        await middleware.InvokeAsync(context);

        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"].ToString().Should().Be("nosniff");
        headers["X-Frame-Options"].ToString().Should().Be("DENY");
        headers["Referrer-Policy"].ToString().Should().Be("no-referrer");
        headers["Permissions-Policy"].ToString().Should().Be("geolocation=(), microphone=(), camera=()");
        headers.ContainsKey("Content-Security-Policy").Should().BeFalse();
    }
}
