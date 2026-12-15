using System.Text;
using KnowledgeHub.Application.Configurations;
using KnowledgeHub.Application.Services;
using KnowledgeHub.Domain.Entities;
using KnowledgeHub.Domain.Enums;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace KnowledgeHub.Tests;

public class TokenServiceTests
{
    private static readonly JwtConfigs Configs = new()
    {
        Issuer = "KnowledgeHub",
        Audience = "KnowledgeHub.Web",
        SigningKey = "test-signing-key-that-is-at-least-32-characters-long",
        ExpiresMinutes = 60,
    };

    private static readonly User Sara = new()
    {
        Id = Guid.NewGuid(),
        Email = "sara@northstar.local",
        FullName = "Sara Khan",
        Role = UserRole.Employee,
        Department = "HR",
    };

    private readonly TokenService tokenService = new(Options.Create(Configs));

    [Fact]
    public void CreateToken_PutsTheUserIntoTheClaims()
    {
        var (token, _) = tokenService.CreateToken(Sara);

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);
        Assert.Equal(Sara.Id.ToString(), jwt.Subject);
        Assert.Equal("sara@northstar.local", jwt.GetClaim(JwtRegisteredClaimNames.Email).Value);
        Assert.Equal("Employee", jwt.GetClaim("role").Value);
        Assert.Equal("HR", jwt.GetClaim(TokenService.DepartmentClaim).Value);
    }

    [Fact]
    public void CreateToken_ExpiresAfterTheConfiguredMinutes()
    {
        var (_, expiresAt) = tokenService.CreateToken(Sara);

        var expected = DateTime.UtcNow.AddMinutes(Configs.ExpiresMinutes);
        Assert.InRange(expiresAt, expected.AddSeconds(-30), expected.AddSeconds(30));
    }

    [Fact]
    public async Task Token_IsValid_WithTheSameKey()
    {
        var (token, _) = tokenService.CreateToken(Sara);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, ValidationParameters(Configs.SigningKey));

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Token_IsRejected_WhenSignedWithAnotherKey()
    {
        // Someone who doesn't know our key can't make a token we accept.
        var (token, _) = tokenService.CreateToken(Sara);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(
            token, ValidationParameters("a-completely-different-key-of-32-plus-characters"));

        Assert.False(result.IsValid);
    }

    private static TokenValidationParameters ValidationParameters(string key) => new()
    {
        ValidIssuer = Configs.Issuer,
        ValidAudience = Configs.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
    };
}
