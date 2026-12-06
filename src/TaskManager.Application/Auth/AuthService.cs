using System.Diagnostics.CodeAnalysis;
using TaskManager.Application.Abstractions;
using TaskManager.Application.Exceptions;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Application.Auth;

internal sealed class AuthService(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    ITokenGenerator tokenGenerator,
    TimeProvider timeProvider) : IAuthService
{
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;

    public async Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        EnsureRegistrationIsValid(request);

        if (await userRepository.EmailExistsAsync(User.NormalizeEmail(request.Email), cancellationToken))
        {
            throw new EmailAlreadyRegisteredException();
        }

        var user = User.Create(
            request.Name,
            request.Email,
            passwordHasher.Hash(request.Password),
            timeProvider.GetUtcNow().UtcDateTime);

        await userRepository.AddAsync(user, cancellationToken);

        return UserResponse.From(user);
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByEmailAsync(User.NormalizeEmail(request.Email), cancellationToken);

        if (!PasswordMatches(user, request.Password))
        {
            throw new InvalidCredentialsException();
        }

        var token = tokenGenerator.Generate(user);

        return new LoginResponse(token.Value, token.ExpiresAt, UserResponse.From(user));
    }

    public async Task<UserResponse> GetUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User was not found.");

        return UserResponse.From(user);
    }

    private static void EnsureRegistrationIsValid(RegisterRequest request)
    {
        var errors = User.Validate(request.Name, request.Email);

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length is < PasswordMinLength or > PasswordMaxLength)
        {
            errors["password"] = [$"Password must be between {PasswordMinLength} and {PasswordMaxLength} characters."];
        }

        if (errors.Count > 0)
        {
            throw new DomainValidationException(errors);
        }
    }

    private bool PasswordMatches([NotNullWhen(true)] User? user, string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return false;
        }

        if (user is null)
        {
            // Costs the same as checking a real password, so the response time does not reveal which emails are registered.
            passwordHasher.Hash(password);

            return false;
        }

        return passwordHasher.Verify(user.PasswordHash, password);
    }
}
