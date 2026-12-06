using System.Security.Claims;
using TaskManager.Api.Extensions;

namespace TaskManager.Api.Tests.Controllers;

public class ClaimsPrincipalExtensionsTests
{
    [Fact]
    public void GetUserId_ReadsTheSubClaim()
    {
        var userId = Guid.NewGuid();
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", userId.ToString())]));

        Assert.Equal(userId, principal.GetUserId());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-guid")]
    public void GetUserId_WithoutAValidSubClaim_Throws(string? sub)
    {
        Claim[] claims = sub is null ? [] : [new Claim("sub", sub)];
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims));

        Assert.Throws<InvalidOperationException>(() => principal.GetUserId());
    }
}
