using DigitalWallet.Domain.Entities;
using DigitalWallet.Domain.Enums;
using DigitalWallet.Infrastructure.Security;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DigitalWallet.Tests.Infrastructure;

public sealed class JwtTokenServiceTests
{
    private const string TestSecret = "unit-test-secret-key-0123456789-abcdefghij";

    private static JwtSettings CreateSettings(string secret = TestSecret) => new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        SecretKey = secret,
        AccessTokenExpirationMinutes = 15,
        RefreshTokenExpirationDays = 7
    };

    private static JwtTokenService CreateSut(JwtSettings? settings = null)
        => new(Options.Create(settings ?? CreateSettings()));

    private static User CreateUser(UserRole role = UserRole.Admin)
        => User.Create("Admin@DigitalWallet.dev", "hash", "Test Admin", role);

    [Fact]
    public async Task GenerateAccessToken_ShouldContainSubEmailRoleAndBeValidWithSameKey()
    {
        var user = CreateUser();
        var settings = CreateSettings();

        var result = CreateSut(settings).GenerateAccessToken(user);

        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(result.Token, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = settings.Issuer,
            ValidateAudience = true,
            ValidAudience = settings.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = settings.CreateSigningKey(),
            ClockSkew = TimeSpan.Zero
        });

        validation.IsValid.Should().BeTrue();
        var jwt = (JsonWebToken)validation.SecurityToken;
        jwt.GetClaim("sub").Value.Should().Be(user.Id.ToString());
        jwt.GetClaim("email").Value.Should().Be("admin@digitalwallet.dev");
        jwt.GetClaim("role").Value.Should().Be("Admin");
        jwt.GetClaim("name").Value.Should().Be("Test Admin");
        jwt.GetClaim("jti").Value.Should().NotBeNullOrWhiteSpace();
        jwt.Alg.Should().Be("HS256");
        result.ExpiresAt.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(15), TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task GenerateAccessToken_ValidatedWithDifferentKey_ShouldBeInvalid()
    {
        var token = CreateSut().GenerateAccessToken(CreateUser()).Token;
        var otherSettings = CreateSettings("another-secret-key-0123456789-abcdefghijk");

        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = otherSettings.Issuer,
            ValidAudience = otherSettings.Audience,
            IssuerSigningKey = otherSettings.CreateSigningKey()
        });

        validation.IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("too-short-secret")]
    public void GenerateAccessToken_WithMissingOrShortSecret_ShouldThrowMeaningfulError(string secret)
    {
        var sut = CreateSut(CreateSettings(secret));

        var act = () => sut.GenerateAccessToken(CreateUser());

        act.Should().Throw<InvalidOperationException>().WithMessage("*SecretKey*32*");
    }

    [Fact]
    public void GenerateRefreshToken_ShouldReturnRandomTokenWithMatchingSha256HashAndExpiry()
    {
        var sut = CreateSut();

        var first = sut.GenerateRefreshToken();
        var second = sut.GenerateRefreshToken();

        first.Token.Should().NotBe(second.Token);
        first.Token.Length.Should().BeGreaterThanOrEqualTo(80);
        first.TokenHash.Should().MatchRegex("^[0-9a-f]{64}$");
        first.TokenHash.Should().Be(sut.HashRefreshToken(first.Token));
        first.TokenHash.Should().NotBe(first.Token);
        first.ExpiresAt.Should().BeCloseTo(DateTime.UtcNow.AddDays(7), TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void HashRefreshToken_ShouldBeDeterministicAndInputSensitive()
    {
        var sut = CreateSut();

        sut.HashRefreshToken("abc").Should().Be(sut.HashRefreshToken("abc"));
        sut.HashRefreshToken("abc").Should().NotBe(sut.HashRefreshToken("abd"));
        // SHA-256("abc") bilinen test vektörü
        sut.HashRefreshToken("abc").Should().Be("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
    }
}
