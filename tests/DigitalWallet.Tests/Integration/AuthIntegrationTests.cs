using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DigitalWallet.Application.Features.Auth;
using FluentAssertions;

namespace DigitalWallet.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
public sealed class AuthIntegrationTests
{
    private const string SeedAdminEmail = "admin@digitalwallet.dev";
    private const string SeedAdminPassword = "Dev!Admin#Wallet2026";
    private const string ValidPassword = "Str0ng!Password2026";

    private readonly CustomWebApplicationFactory _factory;

    public AuthIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static string UniqueEmail(string prefix)
        => $"{prefix}-{Guid.NewGuid():N}@test.digitalwallet.dev";

    [Fact]
    public async Task Login_WithSeedAdminCredentials_ShouldReturn200WithAdminRoleAndTokens()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginCommand(SeedAdminEmail, SeedAdminPassword));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var payload = await response.Content.ReadFromJsonAsync<AuthTokenResponse>();
        payload.Should().NotBeNull();
        payload!.Email.Should().Be(SeedAdminEmail);
        payload.Role.Should().Be("Admin");
        payload.AccessToken.Should().NotBeNullOrWhiteSpace();
        payload.RefreshToken.Should().NotBeNullOrWhiteSpace();
        payload.AccessTokenExpiresAt.Should().BeAfter(DateTime.UtcNow);
        payload.RefreshTokenExpiresAt.Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public async Task Register_NewUserThenDuplicateEmail_ShouldReturn201Then409WithProblemDetails()
    {
        using var client = _factory.CreateClient();
        var email = UniqueEmail("register");
        var command = new RegisterUserCommand(email, ValidPassword, "Test Kullanıcısı");

        var firstResponse = await client.PostAsJsonAsync("/api/v1/auth/register", command);

        firstResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await firstResponse.Content.ReadFromJsonAsync<RegisterUserResponse>();
        created.Should().NotBeNull();
        created!.Email.Should().Be(email);
        created.Role.Should().Be("User");

        var duplicateResponse = await client.PostAsJsonAsync("/api/v1/auth/register", command);

        duplicateResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
        duplicateResponse.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var doc = JsonDocument.Parse(await duplicateResponse.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("status").GetInt32().Should().Be(409);
        doc.RootElement.GetProperty("correlationId").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Refresh_ShouldRotateTokenAndRejectReusedOldToken()
    {
        using var client = _factory.CreateClient();
        var email = UniqueEmail("refresh");

        var regResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterUserCommand(email, ValidPassword, "Refresh Kullanıcısı"));
        regResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var loginResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginCommand(email, ValidPassword));
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var initialTokens = (await loginResponse.Content.ReadFromJsonAsync<AuthTokenResponse>())!;

        var refreshResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshTokenCommand(initialTokens.RefreshToken));

        refreshResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var rotatedTokens = (await refreshResponse.Content.ReadFromJsonAsync<AuthTokenResponse>())!;
        rotatedTokens.RefreshToken.Should().NotBe(initialTokens.RefreshToken);
        rotatedTokens.AccessToken.Should().NotBeNullOrWhiteSpace();

        var reuseOldResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshTokenCommand(initialTokens.RefreshToken));

        reuseOldResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Revoke_ShouldReturn204AndInvalidateRefreshToken()
    {
        using var client = _factory.CreateClient();
        var email = UniqueEmail("revoke");

        await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterUserCommand(email, ValidPassword, "Revoke Kullanıcısı"));

        var loginResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginCommand(email, ValidPassword));
        var tokens = (await loginResponse.Content.ReadFromJsonAsync<AuthTokenResponse>())!;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        var revokeResponse = await client.PostAsync("/api/v1/auth/revoke", content: null);

        revokeResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var refreshAfterRevoke = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new RefreshTokenCommand(tokens.RefreshToken));

        refreshAfterRevoke.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
