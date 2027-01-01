using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Domain.Entities;
using DigitalWallet.Domain.Enums;
using DigitalWallet.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DigitalWallet.Infrastructure.Persistence.Seed;

/// <summary>
/// Idempotent başlangıç verisi: varsayılan Admin kullanıcısı ve sistem settlement cüzdanı.
/// Tekrar çalıştırıldığında mevcut kayıtları yeniden eklemez.
/// </summary>
public sealed class DatabaseSeeder
{
    public static readonly Guid AdminUserId = Guid.Parse("00000000-0000-0000-0000-00000000a001");
    public static readonly Guid SettlementWalletTryId = Guid.Parse("00000000-0000-0000-0000-00000000b001");

    public const string AdminEmail = "admin@digitalwallet.dev";
    public const string AdminFullName = "System Administrator";
    public const string SettlementWalletTryNumber = "SYS-SETTLEMENT-TRY";

    // UYARI: YALNIZCA DEVELOPMENT ORTAMI İÇİN varsayılan admin şifresidir.
    // Seeder Program.cs içinde sadece Development ortamında çağrılır.
    // Production'da admin hesabı bu şifreyle ASLA oluşturulmamalıdır.
    private const string DevelopmentAdminPassword = "Dev!Admin#Wallet2026";

    private readonly ApplicationDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        ApplicationDbContext dbContext,
        IPasswordHasher passwordHasher,
        ILogger<DatabaseSeeder> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedAdminUserAsync(cancellationToken);
        await SeedSettlementWalletAsync(cancellationToken);
    }

    private async Task SeedAdminUserAsync(CancellationToken cancellationToken)
    {
        var exists = await _dbContext.Users
            .AnyAsync(u => u.Id == AdminUserId || u.Email == AdminEmail, cancellationToken);

        if (exists)
        {
            _logger.LogInformation("Seed: Admin kullanıcısı zaten mevcut, atlandı.");
            return;
        }

        var admin = User.Create(
            AdminEmail,
            _passwordHasher.Hash(DevelopmentAdminPassword),
            AdminFullName,
            UserRole.Admin,
            AdminUserId);

        _dbContext.Users.Add(admin);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Seed: Admin kullanıcısı oluşturuldu ({UserId}).", AdminUserId);
    }

    private async Task SeedSettlementWalletAsync(CancellationToken cancellationToken)
    {
        var exists = await _dbContext.Wallets
            .AnyAsync(w => w.Id == SettlementWalletTryId || w.WalletNumber == SettlementWalletTryNumber, cancellationToken);

        if (exists)
        {
            _logger.LogInformation("Seed: Sistem settlement cüzdanı zaten mevcut, atlandı.");
            return;
        }

        var wallet = Wallet.CreateSystemWallet(
            AdminUserId,
            SettlementWalletTryNumber,
            Currency.TRY,
            SettlementWalletTryId);

        _dbContext.Wallets.Add(wallet);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Seed: Sistem settlement cüzdanı oluşturuldu ({WalletNumber}).", SettlementWalletTryNumber);
    }
}
