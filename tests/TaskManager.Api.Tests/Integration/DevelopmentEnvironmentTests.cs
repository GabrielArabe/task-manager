using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TaskManager.Application.Auth;
using TaskManager.Application.Tasks;

namespace TaskManager.Api.Tests.Integration;

[Trait("Category", "SqlServer")]
public class DevelopmentEnvironmentTests(DevelopmentApiFactory factory) : IClassFixture<DevelopmentApiFactory>
{
    private const string DemoEmail = "demo@taskmanager.dev";
    private const string DemoPassword = "Demo@12345";

    [Fact]
    public async Task DemoAccount_CanLogInAndHasTasks()
    {
        var client = factory.CreateClient();

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(DemoEmail, DemoPassword));

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var session = await login.ReadAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        var tasks = await (await client.GetAsync("/api/tasks")).ReadAsync<List<TaskResponse>>();
        Assert.NotEmpty(tasks);
    }

    [Fact]
    public async Task SwaggerUi_IsReachableWithoutAToken()
    {
        var response = await factory.CreateClient().GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task OpenApiDocument_AsksForATokenOnlyOnProtectedOperations()
    {
        var document = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var paths = document.GetProperty("paths");

        Assert.True(document.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Bearer", out _));
        Assert.False(document.TryGetProperty("security", out _));
        Assert.True(AsksForToken(paths, "/api/tasks", "get"));
        Assert.True(AsksForToken(paths, "/api/tasks/{id}", "delete"));
        Assert.True(AsksForToken(paths, "/api/auth/me", "get"));
        Assert.False(AsksForToken(paths, "/api/auth/login", "post"));
        Assert.False(AsksForToken(paths, "/api/auth/register", "post"));
    }

    private static bool AsksForToken(JsonElement paths, string path, string method) =>
        paths.GetProperty(path).GetProperty(method).TryGetProperty("security", out var requirements)
        && requirements.EnumerateArray().Any(requirement => requirement.TryGetProperty("Bearer", out _));
}
