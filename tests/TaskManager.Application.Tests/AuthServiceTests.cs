using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TaskManager.Application.Abstractions;
using TaskManager.Application.Auth;
using TaskManager.Application.Exceptions;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Application.Tests;

public class AuthServiceTests
{
    private const string Password = "correct-horse";
    private const string PasswordHash = "hashed:correct-horse";
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _passwordHasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenGenerator _tokenGenerator = Substitute.For<ITokenGenerator>();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _passwordHasher.Hash(Arg.Any<string>()).Returns(call => $"hashed:{call.Arg<string>()}");
        _passwordHasher.Verify(PasswordHash, Password).Returns(true);
        _service = new AuthService(_userRepository, _passwordHasher, _tokenGenerator, new FakeTimeProvider(Now));
    }

    [Fact]
    public async Task RegisterAsync_WithValidRequest_StoresUserWithHashedPassword()
    {
        var result = await _service.RegisterAsync(new RegisterRequest("Ada Lovelace", "Ada@Example.com", Password));

        Assert.Equal("Ada Lovelace", result.Name);
        Assert.Equal("ada@example.com", result.Email);
        await _userRepository.Received(1).AddAsync(
            Arg.Is<User>(user => user.Id == result.Id
                && user.Email == "ada@example.com"
                && user.PasswordHash == PasswordHash
                && user.CreatedAt == Now.UtcDateTime),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("        ")]
    public async Task RegisterAsync_WithBlankPassword_Throws(string? password)
    {
        var request = new RegisterRequest("Ada", "ada@example.com", password!);

        var exception = await Assert.ThrowsAsync<DomainValidationException>(() => _service.RegisterAsync(request));

        Assert.Equal(["password"], exception.Errors.Keys);
    }

    [Theory]
    [InlineData(AuthService.PasswordMinLength - 1)]
    [InlineData(AuthService.PasswordMaxLength + 1)]
    public async Task RegisterAsync_WithPasswordOutsideTheLengthLimits_Throws(int length)
    {
        var request = new RegisterRequest("Ada", "ada@example.com", new string('a', length));

        var exception = await Assert.ThrowsAsync<DomainValidationException>(() => _service.RegisterAsync(request));

        Assert.Equal(["password"], exception.Errors.Keys);
    }

    [Theory]
    [InlineData(AuthService.PasswordMinLength)]
    [InlineData(AuthService.PasswordMaxLength)]
    public async Task RegisterAsync_WithPasswordAtTheLengthLimits_StoresTheUser(int length)
    {
        var request = new RegisterRequest("Ada", "ada@example.com", new string('a', length));

        await _service.RegisterAsync(request);

        await _userRepository.Received(1).AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RegisterAsync_WithSeveralInvalidFields_ReportsAllOfThem()
    {
        var request = new RegisterRequest("", "not-an-email", "short");

        var exception = await Assert.ThrowsAsync<DomainValidationException>(() => _service.RegisterAsync(request));

        Assert.Equal(["email", "name", "password"], exception.Errors.Keys.Order());
    }

    [Fact]
    public async Task RegisterAsync_WithInvalidData_NeitherHashesThePasswordNorStoresTheUser()
    {
        var request = new RegisterRequest("Ada", "not-an-email", Password);

        await Assert.ThrowsAsync<DomainValidationException>(() => _service.RegisterAsync(request));

        _passwordHasher.DidNotReceiveWithAnyArgs().Hash(default!);
        await _userRepository.DidNotReceiveWithAnyArgs().EmailExistsAsync(default!, default);
        await _userRepository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailIsTakenInAnyCasing_ThrowsBeforeHashingThePassword()
    {
        _userRepository.EmailExistsAsync("ada@example.com", Arg.Any<CancellationToken>()).Returns(true);
        var request = new RegisterRequest("Ada", " ADA@example.com ", Password);

        await Assert.ThrowsAsync<EmailAlreadyRegisteredException>(() => _service.RegisterAsync(request));

        _passwordHasher.DidNotReceiveWithAnyArgs().Hash(default!);
        await _userRepository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsTokenAndUser()
    {
        var user = ExistingUser();
        var expiresAt = Now.UtcDateTime.AddHours(1);
        _tokenGenerator.Generate(user).Returns(new AccessToken("signed-token", expiresAt));

        var result = await _service.LoginAsync(new LoginRequest(" Ada@Example.com ", Password));

        Assert.Equal("signed-token", result.AccessToken);
        Assert.Equal(expiresAt, result.ExpiresAt);
        Assert.Equal(UserResponse.From(user), result.User);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ThrowsInvalidCredentials()
    {
        ExistingUser();

        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => _service.LoginAsync(new LoginRequest("ada@example.com", "wrong-password")));

        _tokenGenerator.DidNotReceiveWithAnyArgs().Generate(default!);
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_ThrowsInvalidCredentials()
    {
        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => _service.LoginAsync(new LoginRequest("nobody@example.com", Password)));

        _tokenGenerator.DidNotReceiveWithAnyArgs().Generate(default!);
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_StillDoesTheWorkOfAPasswordCheck()
    {
        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => _service.LoginAsync(new LoginRequest("nobody@example.com", Password)));

        _passwordHasher.Received(1).Hash(Password);
    }

    [Theory]
    [InlineData("ada@example.com", "")]
    [InlineData("ada@example.com", null)]
    [InlineData("nobody@example.com", "")]
    [InlineData(null, null)]
    public async Task LoginAsync_WithoutPassword_ThrowsInvalidCredentialsWithoutCheckingIt(string? email, string? password)
    {
        ExistingUser();

        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => _service.LoginAsync(new LoginRequest(email!, password!)));

        _passwordHasher.DidNotReceiveWithAnyArgs().Verify(default!, default!);
        _passwordHasher.DidNotReceiveWithAnyArgs().Hash(default!);
        _tokenGenerator.DidNotReceiveWithAnyArgs().Generate(default!);
    }

    [Fact]
    public async Task GetUserAsync_WhenUserExists_ReturnsIt()
    {
        var user = ExistingUser();

        var result = await _service.GetUserAsync(user.Id);

        Assert.Equal(new UserResponse(user.Id, "Ada", "ada@example.com"), result);
    }

    [Fact]
    public async Task GetUserAsync_WhenUserDoesNotExist_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetUserAsync(Guid.NewGuid()));
    }

    private User ExistingUser()
    {
        var user = User.Create("Ada", "ada@example.com", PasswordHash, Now.UtcDateTime);
        _userRepository.GetByEmailAsync("ada@example.com", Arg.Any<CancellationToken>()).Returns(user);
        _userRepository.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        return user;
    }
}
