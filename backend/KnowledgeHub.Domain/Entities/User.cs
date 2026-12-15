using KnowledgeHub.Domain.Enums;

namespace KnowledgeHub.Domain.Entities;

/// <summary>An employee who can log in.</summary>
public class User
{
    public Guid Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    /// <summary>Never the password itself: a salted PBKDF2 hash (see PasswordHasher).</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Employee;

    /// <summary>One of Departments.All, e.g. "HR".</summary>
    public string Department { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
