using TaskManager.Domain.Entities;

namespace TaskManager.Application.Auth;

public sealed record UserResponse(Guid Id, string Name, string Email)
{
    public static UserResponse From(User user) => new(user.Id, user.Name, user.Email);
}
