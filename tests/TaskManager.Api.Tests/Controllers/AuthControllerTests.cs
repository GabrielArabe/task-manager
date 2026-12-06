using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using TaskManager.Api.Controllers;
using TaskManager.Application.Auth;

namespace TaskManager.Api.Tests.Controllers;

public class AuthControllerTests
{
    private static readonly CancellationToken None = CancellationToken.None;
    private static readonly UserResponse User = new(Guid.NewGuid(), "Ada", "ada@example.com");

    private readonly IAuthService _service = Substitute.For<IAuthService>();
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _controller = new AuthController(_service) { ControllerContext = TestPrincipal.AuthenticatedContextFor(User.Id) };
    }

    [Fact]
    public async Task Register_ReturnsCreatedWithTheNewUser()
    {
        var request = new RegisterRequest("Ada", "ada@example.com", "correct-horse");
        _service.RegisterAsync(request, None).Returns(User);

        var result = await _controller.Register(request, None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(AuthController.Me), created.ActionName);
        Assert.Equal(User, created.Value);
    }

    [Fact]
    public async Task Login_ReturnsOkWithTheAccessToken()
    {
        var request = new LoginRequest("ada@example.com", "correct-horse");
        var response = new LoginResponse("signed-token", DateTime.UtcNow.AddHours(1), User);
        _service.LoginAsync(request, None).Returns(response);

        var result = await _controller.Login(request, None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(response, ok.Value);
    }

    [Fact]
    public async Task Me_ReturnsOkWithTheAuthenticatedUser()
    {
        _service.GetUserAsync(User.Id, None).Returns(User);

        var result = await _controller.Me(None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(User, ok.Value);
    }
}
