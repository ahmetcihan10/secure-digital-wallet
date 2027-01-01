using System.Security.Cryptography;
using DigitalWallet.Infrastructure.Security;
using FluentAssertions;

namespace DigitalWallet.Tests.Infrastructure;

public sealed class Pbkdf2PasswordHasherTests
{
    private const string SeedAdminPassword = "Dev!Admin#Wallet2026";

    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Hash_ShouldProduceExpectedFormatAndSizes()
    {
        var hash = _hasher.Hash("Str0ng!Pass");

        var parts = hash.Split('$');
        parts.Should().HaveCount(4);
        parts[0].Should().Be("PBKDF2-SHA256");
        parts[1].Should().Be("600000");
        Convert.FromBase64String(parts[2]).Should().HaveCount(16);
        Convert.FromBase64String(parts[3]).Should().HaveCount(32);
        hash.Should().StartWith("PBKDF2-SHA256$600000$");
    }

    [Fact]
    public void Hash_SamePasswordTwice_ShouldProduceDifferentHashesDueToRandomSalt()
    {
        _hasher.Hash("Str0ng!Pass").Should().NotBe(_hasher.Hash("Str0ng!Pass"));
    }

    [Fact]
    public void Verify_CorrectAndWrongPassword_ShouldReturnExpectedResult()
    {
        var hash = _hasher.Hash("Str0ng!Pass");

        _hasher.Verify("Str0ng!Pass", hash).Should().BeTrue();
        _hasher.Verify("Str0ng!Pass2", hash).Should().BeFalse();
        _hasher.Verify("", hash).Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("PBKDF2-SHA256$600000$onlythree")]
    [InlineData("PBKDF2-SHA1$600000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    [InlineData("PBKDF2-SHA256$abc$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    [InlineData("PBKDF2-SHA256$0$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    [InlineData("PBKDF2-SHA256$-5$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    [InlineData("PBKDF2-SHA256$99999999999$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    [InlineData("PBKDF2-SHA256$600000$***notbase64***$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    [InlineData("PBKDF2-SHA256$600000$AAAA$AAAA")]
    public void Verify_MalformedHash_ShouldReturnFalseWithoutThrowing(string malformed)
    {
        var act = () => _hasher.Verify("Str0ng!Pass", malformed);

        act.Should().NotThrow();
        _hasher.Verify("Str0ng!Pass", malformed).Should().BeFalse();
    }

    [Fact]
    public void Verify_HashInSeederFormat_ShouldBeCompatibleWithSeedAdminPassword()
    {
        // DatabaseSeeder'ın (H3.3.5) eski bağımsız üretim mantığının birebir kopyası:
        // PBKDF2-SHA256, 600.000 iterasyon, 16 bayt salt, 32 bayt hash.
        var salt = RandomNumberGenerator.GetBytes(16);
        var key = Rfc2898DeriveBytes.Pbkdf2(SeedAdminPassword, salt, 600_000, HashAlgorithmName.SHA256, 32);
        var seederStyleHash = string.Join('$', "PBKDF2-SHA256", "600000", Convert.ToBase64String(salt), Convert.ToBase64String(key));

        _hasher.Verify(SeedAdminPassword, seederStyleHash).Should().BeTrue();
        _hasher.Verify("Wrong!Password1", seederStyleHash).Should().BeFalse();
    }

    [Fact]
    public void Hash_ShouldBeVerifiableWithSeedAdminPassword()
    {
        var hash = _hasher.Hash(SeedAdminPassword);

        _hasher.Verify(SeedAdminPassword, hash).Should().BeTrue();
    }
}
