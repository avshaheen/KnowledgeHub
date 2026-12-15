using KnowledgeHub.Domain.Constants;
using KnowledgeHub.Domain.Entities;

namespace KnowledgeHub.Application.Services;

/// <summary>
/// THE access rule, in one place, used by every query that touches documents:
///   - Admins see everything.
///   - Everyone else sees documents for "Everyone" and documents of their own department.
/// Because the rule is part of the SQL query, hidden documents never even leave the database,
/// so the AI can't quote them by mistake.
/// </summary>
public static class DocumentAccess
{
    public static IQueryable<Document> VisibleTo(this IQueryable<Document> documents, ICurrentUser user)
    {
        if (user.IsAdmin)
        {
            return documents;
        }

        var department = user.Department;
        return documents.Where(d => d.Department == Departments.Everyone || d.Department == department);
    }

    public static IQueryable<DocumentChunk> VisibleTo(this IQueryable<DocumentChunk> chunks, ICurrentUser user)
    {
        if (user.IsAdmin)
        {
            return chunks;
        }

        var department = user.Department;
        return chunks.Where(c => c.Document.Department == Departments.Everyone || c.Document.Department == department);
    }
}
