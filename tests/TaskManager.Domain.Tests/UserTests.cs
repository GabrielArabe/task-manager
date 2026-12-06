using TaskManager.Domain.Entities;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Domain.Tests;

public class UserTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_WithValidData_TrimsNameAndNormalizesEmail()
    {
        var user = User.Create("  Ada Lovelace  ", "  Ada@Example.COM ", "hashed-password", Now);

        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal("Ada Lovelace", user.Name);
        Assert.Equal("ada@example.com", user.Email);
        Assert.Equal("hashed-password", user.PasswordHash);
        Assert.Equal(Now, user.CreatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankName_Throws(string? name)
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => User.Create(name, "ada@example.com", "hashed-password", Now));

        Assert.Contains("name", exception.Errors.Keys);
    }

    [Fact]
    public void Create_WithNameAtMaxLength_Succeeds()
    {
        var name = new string('a', User.NameMaxLength);

        var user = User.Create(name, "ada@example.com", "hashed-password", Now);

        Assert.Equal(name, user.Name);
    }

    [Fact]
    public void Create_WithNameOverMaxLength_Throws()
    {
        var name = new string('a', User.NameMaxLength + 1);

        var exception = Assert.Throws<DomainValidationException>(
            () => User.Create(name, "ada@example.com", "hashed-password", Now));

        Assert.Contains("name", exception.Errors.Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("no-dot-in-domain@example")]
    [InlineData("missing-domain@")]
    [InlineData("@missing-local.com")]
    [InlineData("two@@example.com")]
    [InlineData("spaces in@example.com")]
    public void Create_WithInvalidEmail_Throws(string? email)
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => User.Create("Ada", email, "hashed-password", Now));

        Assert.Contains("email", exception.Errors.Keys);
    }

    [Fact]
    public void Create_WithEmailAtMaxLength_Succeeds()
    {
        var email = EmailWithLength(User.EmailMaxLength);

        var user = User.Create("Ada", email, "hashed-password", Now);

        Assert.Equal(email, user.Email);
    }

    [Fact]
    public void Create_WithEmailOverMaxLength_Throws()
    {
        var email = EmailWithLength(User.EmailMaxLength + 1);

        var exception = Assert.Throws<DomainValidationException>(
            () => User.Create("Ada", email, "hashed-password", Now));

        Assert.Contains("email", exception.Errors.Keys);
    }

    [Fact]
    public void Create_WithSeveralInvalidFields_ReportsAllOfThem()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => User.Create("", "not-an-email", "hashed-password", Now));

        Assert.Equal(["email", "name"], exception.Errors.Keys.Order());
    }

    [Fact]
    public void Create_WithoutPasswordHash_Throws()
    {
        Assert.Throws<ArgumentException>(() => User.Create("Ada", "ada@example.com", " ", Now));
    }

    [Fact]
    public void Validate_WithValidData_ReturnsNoErrors()
    {
        Assert.Empty(User.Validate("Ada", "ada@example.com"));
    }

    [Fact]
    public void Validate_WithInvalidData_ReturnsTheSameErrorsCreateWouldThrow()
    {
        var errors = User.Validate(null, null);

        Assert.Equal(["Name is required."], errors["name"]);
        Assert.Equal(["A valid email address is required."], errors["email"]);
    }

    [Theory]
    [InlineData("Ada@Example.com", "ada@example.com")]
    [InlineData("  ada@example.com  ", "ada@example.com")]
    [InlineData(null, "")]
    public void NormalizeEmail_TrimsAndLowercases(string? email, string expected)
    {
        Assert.Equal(expected, User.NormalizeEmail(email));
    }

    private static string EmailWithLength(int length)
    {
        const string domain = "@example.com";

        return new string('a', length - domain.Length) + domain;
    }
}
