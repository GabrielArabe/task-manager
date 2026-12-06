namespace TaskManager.Application.Auth;

public sealed record LoginRequest(string Email, string Password)
{
    // A record prints every property by default, which would put the password in any log of this object.
    public override string ToString() => $"{nameof(LoginRequest)} {{ {nameof(Email)} = {Email} }}";
}
