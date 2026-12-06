using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TaskManager.Application.Abstractions;
using TaskManager.Application.Exceptions;
using TaskManager.Application.Tasks;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Application.Tests;

public class TaskServiceTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    private readonly ITaskRepository _taskRepository = Substitute.For<ITaskRepository>();
    private readonly FakeTimeProvider _timeProvider = new(Now);
    private readonly TaskService _service;

    public TaskServiceTests()
    {
        _service = new TaskService(_taskRepository, _timeProvider);
    }

    [Fact]
    public async Task ListAsync_ReturnsTheUsersTasks()
    {
        var task = NewTask("Write report");
        StoredTasksAre(task);

        var result = await _service.ListAsync(UserId);

        Assert.Equal(TaskResponse.From(task), Assert.Single(result));
    }

    [Fact]
    public async Task ListAsync_PutsOpenTasksByDueDateThenUndatedThenFinished()
    {
        StoredTasksAre(
            NewTask("Finished", TaskItemStatus.Done, new DateOnly(2026, 1, 1)),
            NewTask("Undated"),
            NewTask("Due later", TaskItemStatus.InProgress, new DateOnly(2026, 3, 1)),
            NewTask("Due sooner", TaskItemStatus.Todo, new DateOnly(2026, 2, 1)));

        var result = await _service.ListAsync(UserId);

        Assert.Equal(["Due sooner", "Due later", "Undated", "Finished"], result.Select(task => task.Title));
    }

    [Fact]
    public async Task ListAsync_WhenTasksTie_PutsTheOlderOneFirst()
    {
        StoredTasksAre(
            NewTask("Newer", createdAt: Now.UtcDateTime.AddMinutes(5)),
            NewTask("Older", createdAt: Now.UtcDateTime));

        var result = await _service.ListAsync(UserId);

        Assert.Equal(["Older", "Newer"], result.Select(task => task.Title));
    }

    [Fact]
    public async Task GetAsync_WhenTaskExists_ReturnsIt()
    {
        var task = NewTask("Write report");
        _taskRepository.GetByIdAsync(UserId, task.Id, Arg.Any<CancellationToken>()).Returns(task);

        var result = await _service.GetAsync(UserId, task.Id);

        Assert.Equal(TaskResponse.From(task), result);
    }

    [Fact]
    public async Task GetAsync_WhenTaskDoesNotExist_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(UserId, Guid.NewGuid()));
    }

    [Fact]
    public async Task GetAsync_AsksTheRepositoryForTheCallersTaskOnly()
    {
        var task = NewTask("Private");
        _taskRepository.GetByIdAsync(UserId, task.Id, Arg.Any<CancellationToken>()).Returns(task);
        var anotherUserId = Guid.NewGuid();

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(anotherUserId, task.Id));

        await _taskRepository.Received(1).GetByIdAsync(anotherUserId, task.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_PersistsAndReturnsTheTask()
    {
        var dueDate = new DateOnly(2026, 2, 1);
        var request = new SaveTaskRequest("Write report", "Quarterly numbers", TaskItemStatus.InProgress, dueDate);

        var result = await _service.CreateAsync(UserId, request);

        Assert.Equal("Write report", result.Title);
        Assert.Equal("Quarterly numbers", result.Description);
        Assert.Equal(TaskItemStatus.InProgress, result.Status);
        Assert.Equal(dueDate, result.DueDate);
        Assert.Equal(Now.UtcDateTime, result.CreatedAt);
        await _taskRepository.Received(1).AddAsync(
            Arg.Is<TaskItem>(task => task.Id == result.Id && task.UserId == UserId && task.Title == "Write report"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_WithInvalidRequest_ThrowsAndDoesNotPersist()
    {
        var request = new SaveTaskRequest("   ");

        await Assert.ThrowsAsync<DomainValidationException>(() => _service.CreateAsync(UserId, request));

        await _taskRepository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task UpdateAsync_WhenTaskExists_UpdatesAndPersists()
    {
        var task = NewTask("Old title");
        _taskRepository.GetByIdAsync(UserId, task.Id, Arg.Any<CancellationToken>()).Returns(task);
        _timeProvider.Advance(TimeSpan.FromHours(1));
        var request = new SaveTaskRequest("New title", "Details", TaskItemStatus.Done, new DateOnly(2026, 3, 1));

        var result = await _service.UpdateAsync(UserId, task.Id, request);

        Assert.Equal("New title", result.Title);
        Assert.Equal(TaskItemStatus.Done, result.Status);
        Assert.Equal(Now.UtcDateTime, result.CreatedAt);
        Assert.Equal(Now.UtcDateTime.AddHours(1), result.UpdatedAt);
        await _taskRepository.Received(1).UpdateAsync(task, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_WhenTaskDoesNotExist_ThrowsNotFound()
    {
        var request = new SaveTaskRequest("Title");

        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(UserId, Guid.NewGuid(), request));

        await _taskRepository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task UpdateAsync_WithInvalidRequest_ThrowsAndDoesNotPersist()
    {
        var task = NewTask("Title");
        _taskRepository.GetByIdAsync(UserId, task.Id, Arg.Any<CancellationToken>()).Returns(task);
        var request = new SaveTaskRequest("");

        await Assert.ThrowsAsync<DomainValidationException>(() => _service.UpdateAsync(UserId, task.Id, request));

        await _taskRepository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
    }

    [Fact]
    public async Task DeleteAsync_WhenTaskExists_DeletesIt()
    {
        var task = NewTask("Title");
        _taskRepository.GetByIdAsync(UserId, task.Id, Arg.Any<CancellationToken>()).Returns(task);

        await _service.DeleteAsync(UserId, task.Id);

        await _taskRepository.Received(1).DeleteAsync(task, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_WhenTaskDoesNotExist_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(UserId, Guid.NewGuid()));

        await _taskRepository.DidNotReceiveWithAnyArgs().DeleteAsync(default!, default);
    }

    private void StoredTasksAre(params TaskItem[] tasks) =>
        _taskRepository.ListByUserAsync(UserId, Arg.Any<CancellationToken>()).Returns(tasks);

    private static TaskItem NewTask(
        string title,
        TaskItemStatus status = TaskItemStatus.Todo,
        DateOnly? dueDate = null,
        DateTime? createdAt = null) =>
        TaskItem.Create(UserId, title, null, status, dueDate, createdAt ?? Now.UtcDateTime);
}
