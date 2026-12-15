using System.Security.Claims;
using System.Text;
using KnowledgeHub.Application.Configurations;
using KnowledgeHub.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace KnowledgeHub.Application.Services;

/// <summary>Makes the JWT (login token) that the Angular app sends with every request.</summary>
public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateToken(User user);
}

public class TokenService : ITokenService
{
    /// <summary>Our own claim name for the department (the others are standard JWT names).</summary>
    public const string DepartmentClaim = "department";

    private readonly JwtConfigs configs;

    public TokenService(IOptions<JwtConfigs> options)
    {
        configs = options.Value;
    }

    public (string Token, DateTime ExpiresAt) CreateToken(User user)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(configs.ExpiresMinutes);

        // The token carries who the user is. It is signed, so the user can't change it
        // (e.g. turn "Employee" into "Admin") without the signature failing.
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = configs.Issuer,
            Audience = configs.Audience,
            Expires = expiresAt,
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Name, user.FullName),
                new Claim("role", user.Role.ToString()),
                new Claim(DepartmentClaim, user.Department),
            }),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configs.SigningKey)),
                SecurityAlgorithms.HmacSha256),
        };

        return (new JsonWebTokenHandler().CreateToken(descriptor), expiresAt);
    }
}
