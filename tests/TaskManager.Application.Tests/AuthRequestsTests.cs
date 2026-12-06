using TaskManager.Application.Auth;

namespace TaskManager.Application.Tests;

public class AuthRequestsTests
{
    private const string Password = "correct-horse";

    [Fact]
    public void LoginRequest_ToString_LeavesThePasswordOut()
    {
        var text = new LoginRequest("ada@example.com", Password).ToString();

        Assert.Contains("ada@example.com", text);
        Assert.DoesNotContain(Password, text);
    }

    [Fact]
    public void RegisterRequest_ToString_LeavesThePasswordOut()
    {
        var text = new RegisterRequest("Ada", "ada@example.com", Password).ToString();

        Assert.Contains("ada@example.com", text);
        Assert.DoesNotContain(Password, text);
    }
}
