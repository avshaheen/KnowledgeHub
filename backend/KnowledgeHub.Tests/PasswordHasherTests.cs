using KnowledgeHub.Application.Services;

namespace KnowledgeHub.Tests;

public class PasswordHasherTests
{
    private readonly PasswordHasher hasher = new();

    [Fact]
    public void Verify_ReturnsTrue_ForTheRightPassword()
    {
        var hash = hasher.Hash("Password123!");

        Assert.True(hasher.Verify("Password123!", hash));
    }

    [Fact]
    public void Verify_ReturnsFalse_ForAWrongPassword()
    {
        var hash = hasher.Hash("Password123!");

        Assert.False(hasher.Verify("password123!", hash));
    }

    [Fact]
    public void Hash_IsDifferentEveryTime_BecauseOfTheRandomSalt()
    {
        Assert.NotEqual(hasher.Hash("same password"), hasher.Hash("same password"));
    }

    [Fact]
    public void Hash_NeverContainsThePassword()
    {
        Assert.DoesNotContain("Password123!", hasher.Hash("Password123!"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("abc.def.ghi")]
    public void Verify_ReturnsFalse_ForAMalformedHash(string storedHash)
    {
        Assert.False(hasher.Verify("Password123!", storedHash));
    }
}
