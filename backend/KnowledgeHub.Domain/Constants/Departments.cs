namespace KnowledgeHub.Domain.Constants;

/// <summary>
/// Every user belongs to one department, and every document is visible to one department
/// (or to Everyone). This is what decides who may see what.
/// </summary>
public static class Departments
{
    /// <summary>A document for the whole company.</summary>
    public const string Everyone = "Everyone";

    public const string HR = "HR";
    public const string Engineering = "Engineering";
    public const string Finance = "Finance";
    public const string Sales = "Sales";
    public const string Management = "Management";

    /// <summary>Departments a user can belong to.</summary>
    public static readonly string[] All = [HR, Engineering, Finance, Sales, Management];

    /// <summary>Who a document can be shared with: everyone, or one department.</summary>
    public static readonly string[] DocumentVisibility = [Everyone, .. All];
}
