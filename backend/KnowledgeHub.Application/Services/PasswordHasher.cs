using System.Security.Cryptography;

namespace KnowledgeHub.Application.Services;

/// <summary>Turns passwords into hashes and checks them. Passwords are never saved as plain text.</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string storedHash);
}

/// <summary>
/// PBKDF2 with SHA-256 (built into .NET). Saved as "iterations.salt.hash":
///   - salt: 16 random bytes per user, so two users with the same password get different hashes
///   - iterations: 100,000 rounds, so guessing passwords is slow for an attacker
/// </summary>
public class PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);

        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public bool Verify(string password, string storedHash)
    {
        var parts = storedHash.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations))
        {
            return false;
        }

        var salt = Convert.FromBase64String(parts[1]);
        var expected = Convert.FromBase64String(parts[2]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);

        // Compares in constant time, so the response time doesn't leak how many bytes matched.
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
