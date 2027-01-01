using DigitalWallet.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Testcontainers.PostgreSql;

namespace DigitalWallet.Tests.Integration;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TestJwtSecretKey =
        "integration-test-only-secret-key-0123456789-abcdefghijklmnopqrstuvwxyz";

    private readonly PostgreSqlContainer _postgresContainer = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("digital_wallet_test")
        .WithUsername("wallet_test_user")
        .WithPassword("wallet_test_password")
        .Build();

    public string ConnectionString => _postgresContainer.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _postgresContainer.StartAsync();

        // Program.cs Development başlangıcında DatabaseSeeder çalıştırdığı için şemayı önce uygula.
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(ConnectionString, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
                npgsql.MigrationsHistoryTable("__ef_migrations_history");
            })
            .Options;

        await using var dbContext = new ApplicationDbContext(options);
        await dbContext.Database.MigrateAsync();

        // Host'u bir kez başlatarak idempotent DatabaseSeeder (Admin + SYS-SETTLEMENT-TRY) çalışmasını garanti et.
        using var _ = CreateClient();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = ConnectionString,
                ["JwtSettings:Issuer"] = "DigitalWallet.API",
                ["JwtSettings:Audience"] = "DigitalWallet.Clients",
                ["JwtSettings:SecretKey"] = TestJwtSecretKey,
                ["JwtSettings:AccessTokenExpirationMinutes"] = "15",
                ["JwtSettings:RefreshTokenExpirationDays"] = "7",
                ["RateLimiting:AuthPermitLimit"] = "1000",
                ["RateLimiting:AuthWindowSeconds"] = "60",
                ["RateLimiting:ApiPermitLimit"] = "1000",
                ["RateLimiting:ApiWindowSeconds"] = "60"
            });
        });
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgresContainer.DisposeAsync();
    }
}
