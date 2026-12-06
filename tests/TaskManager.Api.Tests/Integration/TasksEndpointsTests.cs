using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Application.Tasks;
using TaskManager.Domain.Enums;

namespace TaskManager.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
[Trait("Category", "SqlServer")]
public class TasksEndpointsTests(ApiFactory factory)
{
    private static readonly SaveTaskRequest ValidTask = new("Write report", "Quarterly numbers", TaskItemStatus.Todo, new DateOnly(2026, 2, 1));

    [Theory]
    [InlineData("GET", "/api/tasks")]
    [InlineData("POST", "/api/tasks")]
    [InlineData("GET", "/api/tasks/0198c5a0-0000-7000-8000-000000000000")]
    [InlineData("PUT", "/api/tasks/0198c5a0-0000-7000-8000-000000000000")]
    [InlineData("DELETE", "/api/tasks/0198c5a0-0000-7000-8000-000000000000")]
    public async Task AnyEndpoint_WithoutToken_Returns401(string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);

        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_Returns201WithLocationOfTheNewTask()
    {
        var client = await factory.CreateClientForNewUserAsync();

        var response = await client.PostAsJsonAsync("/api/tasks", ValidTask, ApiClientExtensions.ApiJsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.ReadAsync<TaskResponse>();
        Assert.Equal("Write report", created.Title);
        Assert.Equal("Quarterly numbers", created.Description);
        Assert.Equal(TaskItemStatus.Todo, created.Status);
        Assert.Equal(new DateOnly(2026, 2, 1), created.DueDate);
        Assert.Equal(DateTimeKind.Utc, created.CreatedAt.Kind);

        var fetched = await client.GetAsync(response.Headers.Location);
        Assert.Equal(created, await fetched.ReadAsync<TaskResponse>());
    }

    [Fact]
    public async Task Create_WithOnlyATitle_UsesTheDefaults()
    {
        var client = await factory.CreateClientForNewUserAsync();

        var response = await client.PostJsonAsync("/api/tasks", """{ "title": "Write report" }""");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.ReadAsync<TaskResponse>();
        Assert.Null(created.Description);
        Assert.Equal(TaskItemStatus.Todo, created.Status);
        Assert.Null(created.DueDate);
    }

    [Fact]
    public async Task Create_SerializesStatusAsAString()
    {
        var client = await factory.CreateClientForNewUserAsync();

        var response = await client.PostJsonAsync("/api/tasks", """{ "title": "Write report", "status": "InProgress" }""");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains("\"status\":\"InProgress\"", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Create_WithBlankTitle_Returns400WithErrorsPerField()
    {
        var client = await factory.CreateClientForNewUserAsync();

        var response = await client.PostAsJsonAsync("/api/tasks", ValidTask with { Title = "   " }, ApiClientExtensions.ApiJsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        Assert.Equal(["Title is required."], problem.Errors["title"]);
    }

    [Fact]
    public async Task Create_WithoutTitle_Returns400WithTheSameErrorAsABlankTitle()
    {
        var client = await factory.CreateClientForNewUserAsync();

        var response = await client.PostJsonAsync("/api/tasks", """{ "description": "No title at all" }""");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var error = Assert.Single((await response.ReadAsync<ValidationProblemDetails>()).Errors);
        Assert.Equal("title", error.Key);
        Assert.Equal(["Title is required."], error.Value);
    }

    [Fact]
    public async Task Create_WithSeveralInvalidFields_Returns400WithEveryInvalidField()
    {
        var client = await factory.CreateClientForNewUserAsync();

        var response = await client.PostJsonAsync("/api/tasks", """{ "status": 99 }""");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        Assert.Equal(["status", "title"], problem.Errors.Keys.Order());
    }

    [Theory]
    [InlineData("""{ "title": "Write report", "status": "Cancelled" }""")]
    [InlineData("""{ "title": "Write report", "dueDate": "next week" }""")]
    [InlineData("""{ "title": "Write report" """)]
    public async Task Create_WithUnreadableBody_Returns400WithoutExposingSerializerDetails(string json)
    {
        var client = await factory.CreateClientForNewUserAsync();

        var response = await client.PostJsonAsync("/api/tasks", json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("TaskManager", body);
        Assert.DoesNotContain("LineNumber", body);
    }

    [Fact]
    public async Task List_ReturnsOnlyTheCallersTasks()
    {
        var client = await factory.CreateClientForNewUserAsync();
        var otherClient = await factory.CreateClientForNewUserAsync();
        await CreateTaskAsync(client, ValidTask with { Title = "Mine" });
        await CreateTaskAsync(otherClient, ValidTask with { Title = "Not mine" });

        var tasks = await ListTasksAsync(client);

        Assert.Equal(["Mine"], tasks.Select(task => task.Title));
    }

    [Fact]
    public async Task List_ShowsWhatNeedsAttentionFirst()
    {
        var client = await factory.CreateClientForNewUserAsync();
        await CreateTaskAsync(client, new SaveTaskRequest("Finished", null, TaskItemStatus.Done, new DateOnly(2026, 1, 1)));
        await CreateTaskAsync(client, new SaveTaskRequest("Undated", null, TaskItemStatus.Todo, null));
        await CreateTaskAsync(client, new SaveTaskRequest("Due later", null, TaskItemStatus.InProgress, new DateOnly(2026, 3, 1)));
        await CreateTaskAsync(client, new SaveTaskRequest("Due sooner", null, TaskItemStatus.Todo, new DateOnly(2026, 2, 1)));

        var tasks = await ListTasksAsync(client);

        Assert.Equal(["Due sooner", "Due later", "Undated", "Finished"], tasks.Select(task => task.Title));
    }

    [Fact]
    public async Task Update_ReplacesThatTaskOnly()
    {
        var client = await factory.CreateClientForNewUserAsync();
        var untouched = await CreateTaskAsync(client, ValidTask with { Title = "Untouched" });
        var created = await CreateTaskAsync(client, ValidTask);
        var changes = new SaveTaskRequest("Write final report", null, TaskItemStatus.Done, null);

        var response = await client.PutAsJsonAsync($"/api/tasks/{created.Id}", changes, ApiClientExtensions.ApiJsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await GetTaskAsync(client, created.Id);
        Assert.Equal("Write final report", updated.Title);
        Assert.Null(updated.Description);
        Assert.Equal(TaskItemStatus.Done, updated.Status);
        Assert.Null(updated.DueDate);
        Assert.Equal(untouched, await GetTaskAsync(client, untouched.Id));
    }

    [Fact]
    public async Task Update_WithInvalidData_Returns400AndKeepsTheTask()
    {
        var client = await factory.CreateClientForNewUserAsync();
        var created = await CreateTaskAsync(client, ValidTask);
        var invalidChanges = ValidTask with { Title = "", Description = "Changed", Status = TaskItemStatus.Done };

        var response = await client.PutAsJsonAsync($"/api/tasks/{created.Id}", invalidChanges, ApiClientExtensions.ApiJsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(created, await GetTaskAsync(client, created.Id));
    }

    [Fact]
    public async Task Delete_RemovesThatTaskOnly()
    {
        var client = await factory.CreateClientForNewUserAsync();
        var kept = await CreateTaskAsync(client, ValidTask with { Title = "To keep" });
        var created = await CreateTaskAsync(client, ValidTask);

        var response = await client.DeleteAsync($"/api/tasks/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/tasks/{created.Id}")).StatusCode);
        Assert.Equal([kept], await ListTasksAsync(client));
    }

    [Fact]
    public async Task TaskThatDoesNotExist_Returns404ProblemDetails()
    {
        var client = await factory.CreateClientForNewUserAsync();
        await CreateTaskAsync(client, ValidTask);
        var unknownTask = $"/api/tasks/{Guid.NewGuid()}";

        var read = await client.GetAsync(unknownTask);
        var update = await client.PutAsJsonAsync(unknownTask, ValidTask, ApiClientExtensions.ApiJsonOptions);
        var delete = await client.DeleteAsync(unknownTask);

        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Equal("application/problem+json", read.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    [Fact]
    public async Task AnotherUsersTask_CannotBeReadChangedOrDeleted()
    {
        var owner = await factory.CreateClientForNewUserAsync();
        var intruder = await factory.CreateClientForNewUserAsync();
        var task = await CreateTaskAsync(owner, ValidTask);
        await CreateTaskAsync(intruder, ValidTask with { Title = "Intruder's own" });

        var read = await intruder.GetAsync($"/api/tasks/{task.Id}");
        var update = await intruder.PutAsJsonAsync($"/api/tasks/{task.Id}", ValidTask with { Title = "Hacked" }, ApiClientExtensions.ApiJsonOptions);
        var delete = await intruder.DeleteAsync($"/api/tasks/{task.Id}");

        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(task, await GetTaskAsync(owner, task.Id));
    }

    [Fact]
    public async Task UnknownRoute_WithToken_Returns404ProblemDetails()
    {
        var client = await factory.CreateClientForNewUserAsync();

        var response = await client.GetAsync("/api/nothing-here");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private static async Task<TaskResponse> CreateTaskAsync(HttpClient client, SaveTaskRequest task)
    {
        var response = await client.PostAsJsonAsync("/api/tasks", task, ApiClientExtensions.ApiJsonOptions);
        response.EnsureSuccessStatusCode();

        return await response.ReadAsync<TaskResponse>();
    }

    private static async Task<TaskResponse> GetTaskAsync(HttpClient client, Guid taskId)
    {
        var response = await client.GetAsync($"/api/tasks/{taskId}");
        response.EnsureSuccessStatusCode();

        return await response.ReadAsync<TaskResponse>();
    }

    private static async Task<List<TaskResponse>> ListTasksAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/tasks");
        response.EnsureSuccessStatusCode();

        return await response.ReadAsync<List<TaskResponse>>();
    }
}
