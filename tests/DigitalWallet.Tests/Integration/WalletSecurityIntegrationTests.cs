using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DigitalWallet.Application.Features.Auth;
using DigitalWallet.Application.Features.Wallets;
using FluentAssertions;

namespace DigitalWallet.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
public sealed class WalletSecurityIntegrationTests
{
    private const string SeedAdminEmail = "admin@digitalwallet.dev";
    private const string SeedAdminPassword = "Dev!Admin#Wallet2026";
    private const string ValidPassword = "Str0ng!Password2026";

    private readonly CustomWebApplicationFactory _factory;

    public WalletSecurityIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string email, string password)
    {
        var client = _factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginCommand(email, password));
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        var tokens = (await login.Content.ReadFromJsonAsync<AuthTokenResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        return client;
    }

    private async Task<HttpClient> RegisterAndLoginUserAsync(string prefix)
    {
        var email = $"{prefix}-{Guid.NewGuid():N}@test.digitalwallet.dev";
        using var anonClient = _factory.CreateClient();

        var reg = await anonClient.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterUserCommand(email, ValidPassword, $"User {prefix}"));
        reg.StatusCode.Should().Be(HttpStatusCode.Created);

        return await CreateAuthenticatedClientAsync(email, ValidPassword);
    }

    [Fact]
    public async Task Wallets_UnauthenticatedRequest_ShouldReturn401()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/wallets");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Wallets_CreateDuplicateListIdorAndAdminRbacFlow_ShouldEnforceAllSecurityRules()
    {
        using var userAClient = await RegisterAndLoginUserAsync("user-a");
        using var userBClient = await RegisterAndLoginUserAsync("user-b");
        using var adminClient = await CreateAuthenticatedClientAsync(SeedAdminEmail, SeedAdminPassword);

        // 1. Kullanıcı A TRY cüzdanı oluşturur → 201 Created
        var createResponse = await userAClient.PostAsJsonAsync("/api/v1/wallets", new CreateWalletCommand("TRY"));
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var walletA = (await createResponse.Content.ReadFromJsonAsync<WalletResponse>())!;
        walletA.Currency.Should().Be("TRY");
        walletA.Status.Should().Be("Active");
        walletA.Balance.Should().Be(0m);

        // 2. Aynı para biriminde ikinci cüzdan denemesi → 409 Conflict
        var duplicateCreate = await userAClient.PostAsJsonAsync("/api/v1/wallets", new CreateWalletCommand("TRY"));
        duplicateCreate.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // 3. Kullanıcı A kendi cüzdanlarını listeler → 200 OK
        var listResponse = await userAClient.GetAsync("/api/v1/wallets");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var myWallets = (await listResponse.Content.ReadFromJsonAsync<List<WalletResponse>>())!;
        myWallets.Should().ContainSingle(w => w.Id == walletA.Id);

        // 4. Kullanıcı B, Kullanıcı A'nın cüzdanına erişmeye çalışır → IDOR 403 Forbidden
        var idorResponse = await userBClient.GetAsync($"/api/v1/wallets/{walletA.Id}");
        idorResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // 5. Admin, Kullanıcı A'nın cüzdanına erişebilir → 200 OK
        var adminGetResponse = await adminClient.GetAsync($"/api/v1/wallets/{walletA.Id}");
        adminGetResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var adminFetched = (await adminGetResponse.Content.ReadFromJsonAsync<WalletResponse>())!;
        adminFetched.Id.Should().Be(walletA.Id);

        // 6. Normal kullanıcı freeze/activate çağıramaz → RBAC 403 Forbidden
        var userAFreeze = await userAClient.PostAsync($"/api/v1/wallets/{walletA.Id}/freeze", content: null);
        var userBActivate = await userBClient.PostAsync($"/api/v1/wallets/{walletA.Id}/activate", content: null);
        userAFreeze.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        userBActivate.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // 7. Admin cüzdanı dondurur → 200 OK (Frozen), ardından aktifleştirir → 200 OK (Active)
        var adminFreeze = await adminClient.PostAsync($"/api/v1/wallets/{walletA.Id}/freeze", content: null);
        adminFreeze.StatusCode.Should().Be(HttpStatusCode.OK);
        (await adminFreeze.Content.ReadFromJsonAsync<WalletResponse>())!.Status.Should().Be("Frozen");

        var adminActivate = await adminClient.PostAsync($"/api/v1/wallets/{walletA.Id}/activate", content: null);
        adminActivate.StatusCode.Should().Be(HttpStatusCode.OK);
        (await adminActivate.Content.ReadFromJsonAsync<WalletResponse>())!.Status.Should().Be("Active");
    }
}
