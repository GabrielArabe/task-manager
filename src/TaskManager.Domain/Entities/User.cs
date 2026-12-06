using System.Text.RegularExpressions;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Domain.Entities;

public sealed partial class User
{
    public const int NameMaxLength = 100;
    public const int EmailMaxLength = 254;

    private User()
    {
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    public static User Create(string? name, string? email, string passwordHash, DateTime utcNow)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        var errors = Validate(name, email);

        if (errors.Count > 0)
        {
            throw new DomainValidationException(errors);
        }

        return new User
        {
            Id = Guid.NewGuid(),
            Name = NormalizeName(name),
            Email = NormalizeEmail(email),
            PasswordHash = passwordHash,
            CreatedAt = utcNow,
        };
    }

    public static Dictionary<string, string[]> Validate(string? name, string? email)
    {
        var normalizedName = NormalizeName(name);
        var normalizedEmail = NormalizeEmail(email);

        var errors = new Dictionary<string, string[]>();

        if (normalizedName.Length == 0)
        {
            errors["name"] = ["Name is required."];
        }
        else if (normalizedName.Length > NameMaxLength)
        {
            errors["name"] = [$"Name must be at most {NameMaxLength} characters."];
        }

        if (normalizedEmail.Length > EmailMaxLength || !EmailPattern().IsMatch(normalizedEmail))
        {
            errors["email"] = ["A valid email address is required."];
        }

        return errors;
    }

    public static string NormalizeEmail(string? email) => email?.Trim().ToLowerInvariant() ?? string.Empty;

    private static string NormalizeName(string? name) => name?.Trim() ?? string.Empty;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();
}
