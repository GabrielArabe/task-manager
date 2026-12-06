namespace TaskManager.Application.Auth;

public sealed record RegisterRequest(string Name, string Email, string Password)
{
    // A record prints every property by default, which would put the password in any log of this object.
    public override string ToString() =>
        $"{nameof(RegisterRequest)} {{ {nameof(Name)} = {Name}, {nameof(Email)} = {Email} }}";
}
