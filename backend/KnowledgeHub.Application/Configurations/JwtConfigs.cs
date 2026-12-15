using System.ComponentModel.DataAnnotations;

namespace KnowledgeHub.Application.Configurations;

/// <summary>Settings from the "Jwt" section: how login tokens are made and checked.</summary>
public class JwtConfigs
{
    public const string SectionName = "Jwt";

    /// <summary>Who made the token (this API).</summary>
    [Required]
    public string Issuer { get; set; } = "KnowledgeHub";

    /// <summary>Who the token is for (the Angular app).</summary>
    [Required]
    public string Audience { get; set; } = "KnowledgeHub.Web";

    /// <summary>
    /// The secret that signs tokens. Anyone who knows it can make valid tokens,
    /// so in a real app keep it in User Secrets or a vault, never in Git. At least 32 characters.
    /// </summary>
    [Required]
    [MinLength(32)]
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>How long a login lasts.</summary>
    [Range(5, 7 * 24 * 60)]
    public int ExpiresMinutes { get; set; } = 480;
}
