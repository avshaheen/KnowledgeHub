using System.Security.Claims;
using KnowledgeHub.Application.Exceptions;
using KnowledgeHub.Domain.Enums;
using Microsoft.IdentityModel.JsonWebTokens;

namespace KnowledgeHub.Application.Services;

/// <summary>
/// Who is making this request, read from the JWT that ASP.NET Core already checked.
/// Services use this instead of trusting ids sent by the browser.
/// </summary>
public interface ICurrentUser
{
    Guid Id { get; }

    string Department { get; }

    bool IsAdmin { get; }
}

public class CurrentUser : ICurrentUser
{
    private readonly ClaimsPrincipal principal;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        principal = httpContextAccessor.HttpContext?.User ?? new ClaimsPrincipal();
    }

    public Guid Id => Guid.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
        ? id
        : throw AppException.Unauthorized("Please log in.");

    public string Department => principal.FindFirstValue(TokenService.DepartmentClaim) ?? string.Empty;

    public bool IsAdmin => principal.IsInRole(nameof(UserRole.Admin));
}
