namespace KnowledgeHub.Application.Extensions;

/// <summary>Names of the authorization policies, used as [Authorize(Policy = Policies.Admin)].</summary>
public static class Policies
{
    public const string Admin = "Admin";
}
