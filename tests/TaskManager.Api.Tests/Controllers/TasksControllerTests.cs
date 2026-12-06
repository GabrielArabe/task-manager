using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using TaskManager.Api.Controllers;
using TaskManager.Application.Tasks;
using TaskManager.Domain.Enums;

namespace TaskManager.Api.Tests.Controllers;

public class TasksControllerTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly CancellationToken None = CancellationToken.None;
    private static readonly SaveTaskRequest Request = new("Write report", "Quarterly numbers", TaskItemStatus.Todo, new DateOnly(2026, 2, 1));
    private static readonly TaskResponse Response = new(
        Guid.NewGuid(), "Write report", "Quarterly numbers", TaskItemStatus.Todo, new DateOnly(2026, 2, 1), DateTime.UtcNow, DateTime.UtcNow);

    private readonly ITaskService _service = Substitute.For<ITaskService>();
    private readonly TasksController _controller;

    public TasksControllerTests()
    {
        _controller = new TasksController(_service) { ControllerContext = TestPrincipal.AuthenticatedContextFor(UserId) };
    }

    [Fact]
    public async Task List_ReturnsOkWithTheAuthenticatedUsersTasks()
    {
        _service.ListAsync(UserId, None).Returns([Response]);

        var result = await _controller.List(None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal([Response], Assert.IsAssignableFrom<IReadOnlyList<TaskResponse>>(ok.Value));
    }

    [Fact]
    public async Task Get_ReturnsOkWithTheTask()
    {
        _service.GetAsync(UserId, Response.Id, None).Returns(Response);

        var result = await _controller.Get(Response.Id, None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(Response, ok.Value);
    }

    [Fact]
    public async Task Create_ReturnsCreatedPointingAtTheNewTask()
    {
        _service.CreateAsync(UserId, Request, None).Returns(Response);

        var result = await _controller.Create(Request, None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(TasksController.Get), created.ActionName);
        Assert.Equal(Response.Id, created.RouteValues?["id"]);
        Assert.Equal(Response, created.Value);
    }

    [Fact]
    public async Task Update_ReturnsOkWithTheUpdatedTask()
    {
        _service.UpdateAsync(UserId, Response.Id, Request, None).Returns(Response);

        var result = await _controller.Update(Response.Id, Request, None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(Response, ok.Value);
    }

    [Fact]
    public async Task Delete_DeletesTheTaskAndReturnsNoContent()
    {
        var result = await _controller.Delete(Response.Id, None);

        Assert.IsType<NoContentResult>(result);
        await _service.Received(1).DeleteAsync(UserId, Response.Id, None);
    }
}
