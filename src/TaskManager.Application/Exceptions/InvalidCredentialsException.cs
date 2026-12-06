namespace TaskManager.Application.Exceptions;

/// <summary>Deliberately vague: the caller must not learn whether the email or the password was wrong.</summary>
public sealed class InvalidCredentialsException() : Exception("Invalid email or password.");
