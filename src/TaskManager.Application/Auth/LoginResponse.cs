namespace TaskManager.Application.Auth;

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAt, UserResponse User);
