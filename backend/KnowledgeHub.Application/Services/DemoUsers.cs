using KnowledgeHub.Domain.Constants;
using KnowledgeHub.Domain.Enums;

namespace KnowledgeHub.Application.Services;

/// <summary>
/// Users created the first time the API starts in Development (see WebApplicationExtensions.SeedDemoUsersAsync).
/// Demo only: in a real company, users would come from your login system (e.g. Microsoft Entra ID).
/// </summary>
public static class DemoUsers
{
    public const string Password = "Password123!";

    public static readonly (string Email, string FullName, UserRole Role, string Department)[] All =
    [
        ("admin@northstar.local", "Layla Haddad", UserRole.Admin, Departments.Management),
        ("sara@northstar.local", "Sara Khan", UserRole.Employee, Departments.HR),
        ("omar@northstar.local", "Omar Farouk", UserRole.Employee, Departments.Engineering),
        ("maya@northstar.local", "Maya Fernandes", UserRole.Employee, Departments.Sales),
    ];
}
