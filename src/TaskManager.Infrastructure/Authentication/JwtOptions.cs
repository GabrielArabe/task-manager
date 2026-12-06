using System.ComponentModel.DataAnnotations;

namespace TaskManager.Infrastructure.Authentication;

internal sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    /// <summary>Symmetric signing key. HMAC-SHA256 needs at least 256 bits (32 characters).</summary>
    [Required]
    [MinLength(32)]
    public string Key { get; init; } = string.Empty;

    [Range(1, 24 * 60)]
    public int ExpirationMinutes { get; init; } = 60;
}
