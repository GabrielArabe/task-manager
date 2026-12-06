using TaskManager.Domain.Entities;

namespace TaskManager.Application.Abstractions;

public interface ITokenGenerator
{
    AccessToken Generate(User user);
}
