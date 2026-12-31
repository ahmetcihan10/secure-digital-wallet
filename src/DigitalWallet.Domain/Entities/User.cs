using DigitalWallet.Domain.Common;
using DigitalWallet.Domain.Enums;
using DigitalWallet.Domain.Exceptions;

namespace DigitalWallet.Domain.Entities;

public sealed class User : BaseEntity, IAggregateRoot
{
    private readonly List<Wallet> _wallets = [];

    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public string FullName { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    public bool IsActive { get; private set; }

    public string? RefreshToken { get; private set; }

    public DateTime? RefreshTokenExpiresAt { get; private set; }

    public IReadOnlyCollection<Wallet> Wallets => _wallets.AsReadOnly();

    // EF Core için
    private User()
    {
    }

    private User(Guid? id) : base(id)
    {
    }

    public static User Create(
        string email,
        string passwordHash,
        string fullName,
        UserRole role = UserRole.User,
        Guid? id = null)
    {
        DomainGuard.AgainstNullOrWhiteSpace(email, "E-posta");
        DomainGuard.AgainstNullOrWhiteSpace(passwordHash, "Parola özeti");
        DomainGuard.AgainstNullOrWhiteSpace(fullName, "Ad soyad");
        DomainGuard.AgainstUndefined(role, "Kullanıcı rolü");

        return new User(id)
        {
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            FullName = fullName.Trim(),
            Role = role,
            IsActive = true
        };
    }

    public void SetRefreshToken(string refreshToken, DateTime expiresAt)
    {
        DomainGuard.AgainstNullOrWhiteSpace(refreshToken, "Yenileme token'ı");

        if (expiresAt <= DateTime.UtcNow)
        {
            throw new DomainException("Yenileme token'ının son kullanma zamanı gelecekte olmalıdır.");
        }

        RefreshToken = refreshToken;
        RefreshTokenExpiresAt = expiresAt;
        Touch();
    }

    public void RevokeRefreshToken()
    {
        RefreshToken = null;
        RefreshTokenExpiresAt = null;
        Touch();
    }

    public void Deactivate()
    {
        IsActive = false;
        RefreshToken = null;
        RefreshTokenExpiresAt = null;
        Touch();
    }

    public void Activate()
    {
        IsActive = true;
        Touch();
    }
}
