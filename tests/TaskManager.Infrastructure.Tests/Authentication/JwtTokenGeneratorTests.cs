using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TaskManager.Domain.Entities;
using TaskManager.Infrastructure.Authentication;

namespace TaskManager.Infrastructure.Tests.Authentication;

public class JwtTokenGeneratorTests
{
    // "Now" must be the real clock: the token is validated below against the real time.
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private static readonly JwtOptions Options = new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        Key = "unit-test-signing-key-with-32-chars!",
        ExpirationMinutes = 30,
    };

    private readonly User _user = User.Create("Ada Lovelace", "ada@example.com", "hashed-password", Now.UtcDateTime);
    private readonly JwtTokenGenerator _generator = new(Microsoft.Extensions.Options.Options.Create(Options), new FakeTimeProvider(Now));

    [Fact]
    public void Generate_ReturnsTokenCarryingTheUsersIdentity()
    {
        var token = new JsonWebToken(_generator.Generate(_user).Value);

        Assert.Equal(_user.Id.ToString(), token.Subject);
        Assert.Equal("ada@example.com", token.GetClaim(JwtRegisteredClaimNames.Email).Value);
        Assert.Equal("Ada Lovelace", token.GetClaim(JwtRegisteredClaimNames.Name).Value);
        Assert.Equal("test-issuer", token.Issuer);
        Assert.Equal(["test-audience"], token.Audiences);
    }

    [Fact]
    public void Generate_ExpiresAfterTheConfiguredLifetime()
    {
        var accessToken = _generator.Generate(_user);

        var expected = Now.UtcDateTime.AddMinutes(30);
        Assert.Equal(expected, accessToken.ExpiresAt);
        Assert.Equal(expected, new JsonWebToken(accessToken.Value).ValidTo, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Generate_ReturnsTokenThatValidatesWithTheConfiguredKey()
    {
        var result = await ValidateAsync(_generator.Generate(_user).Value, Options.Key);

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Generate_ReturnsTokenThatFailsValidationWithAnotherKey()
    {
        var result = await ValidateAsync(_generator.Generate(_user).Value, "a-completely-different-signing-key!!");

        Assert.IsAssignableFrom<SecurityTokenInvalidSignatureException>(result.Exception);
    }

    private static Task<TokenValidationResult> ValidateAsync(string token, string key) =>
        new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = Options.Issuer,
            ValidAudience = Options.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        });
}
