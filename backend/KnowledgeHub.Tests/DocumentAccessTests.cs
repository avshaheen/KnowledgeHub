using KnowledgeHub.Application.Services;
using KnowledgeHub.Domain.Constants;
using KnowledgeHub.Domain.Entities;

namespace KnowledgeHub.Tests;

/// <summary>The most important rule in the app: who may see which document.</summary>
public class DocumentAccessTests
{
    private static readonly List<Document> Documents =
    [
        NewDocument("Handbook.md", Departments.Everyone),
        NewDocument("Salary-Bands.md", Departments.HR),
        NewDocument("Onboarding.md", Departments.Engineering),
        NewDocument("Commission-Plan.md", Departments.Sales),
    ];

    [Fact]
    public void Employee_SeesEveryoneDocuments_AndTheirOwnDepartment()
    {
        var visible = Documents.AsQueryable().VisibleTo(new FakeUser(Departments.HR, isAdmin: false));

        Assert.Equal(new[] { "Handbook.md", "Salary-Bands.md" }, visible.Select(d => d.FileName).Order());
    }

    [Fact]
    public void Employee_NeverSeesAnotherDepartmentsDocuments()
    {
        var visible = Documents.AsQueryable().VisibleTo(new FakeUser(Departments.Engineering, isAdmin: false));

        Assert.DoesNotContain(visible, d => d.Department == Departments.HR);
        Assert.DoesNotContain(visible, d => d.Department == Departments.Sales);
    }

    [Fact]
    public void Admin_SeesEverything()
    {
        var visible = Documents.AsQueryable().VisibleTo(new FakeUser(Departments.Management, isAdmin: true));

        Assert.Equal(Documents.Count, visible.Count());
    }

    [Fact]
    public void Chunks_FollowTheSameRule_AsTheirDocument()
    {
        // The search works on chunks, so the rule must hold there too: no HR text for Engineering.
        var chunks = Documents.Select(d => new DocumentChunk { Document = d, DocumentId = d.Id, Content = d.FileName }).ToList();

        var visible = chunks.AsQueryable().VisibleTo(new FakeUser(Departments.Engineering, isAdmin: false));

        Assert.Equal(new[] { "Handbook.md", "Onboarding.md" }, visible.Select(c => c.Content).Order());
    }

    private static Document NewDocument(string fileName, string department) => new()
    {
        Id = Guid.NewGuid(),
        FileName = fileName,
        Department = department,
    };

    private sealed class FakeUser(string department, bool isAdmin) : ICurrentUser
    {
        public Guid Id { get; } = Guid.NewGuid();

        public string Department { get; } = department;

        public bool IsAdmin { get; } = isAdmin;
    }
}
