using KnowledgeHub.Domain.Entities;
using KnowledgeHub.Domain.Enums;

namespace KnowledgeHub.Application.Models.ResponseModels;

/// <summary>A user as the frontend sees it (never the password hash).</summary>
public class UserVM
{
    public Guid Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    public string Department { get; set; } = string.Empty;

    public static UserVM FromEntity(User user) => new()
    {
        Id = user.Id,
        Email = user.Email,
        FullName = user.FullName,
        Role = user.Role,
        Department = user.Department,
    };
}

/// <summary>Returned by POST api/auth/login.</summary>
public class LoginResultVM
{
    /// <summary>The JWT. The frontend sends it as "Authorization: Bearer ..." with every request.</summary>
    public string Token { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public UserVM User { get; set; } = null!;
}
