namespace KnowledgeHub.Domain.Enums;

public enum UserRole
{
    /// <summary>Can ask questions about documents for Everyone and for their own department.</summary>
    Employee,

    /// <summary>Can upload and delete documents, and sees every document.</summary>
    Admin,
}
