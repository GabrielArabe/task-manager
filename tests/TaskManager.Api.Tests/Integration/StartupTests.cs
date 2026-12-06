using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;

namespace TaskManager.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
[Trait("Category", "SqlServer")]
public class StartupTests(ApiFactory factory)
{
    [Theory]
    [InlineData("")]
    [InlineData("too-short-to-sign-tokens")]
    public void Startup_WithoutAStrongSigningKey_Fails(string key)
    {
        using var misconfigured = factory.WithWebHostBuilder(builder => builder.UseSetting("Jwt:Key", key));

        Assert.Throws<OptionsValidationException>(() => misconfigured.CreateClient());
    }
}
