using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Infrastructure.Persistence.Repositories;

namespace TaskManager.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "SqlServer")]
public sealed class TaskRepositoryTests
{
    private static readonly DateTime Now = TestDatabase.Now;
    private static readonly CancellationToken None = CancellationToken.None;

    private readonly TestDatabase _database;

    public TaskRepositoryTests(TestDatabase database)
    {
        _database = database;
        _database.Clear();
    }

    [Fact]
    public async Task AddAsync_PersistsEveryField()
    {
        var user = await _database.AddUserAsync();
        var task = TaskItem.Create(user.Id, "Write report", "Quarterly numbers", TaskItemStatus.InProgress, new DateOnly(2026, 2, 1), Now);

        await using (var db = _database.CreateContext())
        {
            await new TaskRepository(db).AddAsync(task, None);
        }

        await using var verification = _database.CreateContext();
        var stored = await new TaskRepository(verification).GetByIdAsync(user.Id, task.Id, None);

        Assert.NotNull(stored);
        Assert.Equal(user.Id, stored.UserId);
        Assert.Equal("Write report", stored.Title);
        Assert.Equal("Quarterly numbers", stored.Description);
        Assert.Equal(TaskItemStatus.InProgress, stored.Status);
        Assert.Equal(new DateOnly(2026, 2, 1), stored.DueDate);
        Assert.Equal(Now, stored.CreatedAt);
        Assert.Equal(Now, stored.UpdatedAt);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsTimestampsAsUtc()
    {
        var user = await _database.AddUserAsync();
        var task = await AddTaskAsync(user.Id, "Title");

        await using var db = _database.CreateContext();
        var stored = await new TaskRepository(db).GetByIdAsync(user.Id, task.Id, None);

        Assert.Equal(DateTimeKind.Utc, stored!.CreatedAt.Kind);
        Assert.Equal(DateTimeKind.Utc, stored.UpdatedAt.Kind);
    }

    [Fact]
    public async Task GetByIdAsync_WhenUserHasSeveralTasks_ReturnsTheRequestedOne()
    {
        var user = await _database.AddUserAsync();
        var first = await AddTaskAsync(user.Id, "First");
        var second = await AddTaskAsync(user.Id, "Second");

        await using var db = _database.CreateContext();
        var repository = new TaskRepository(db);

        Assert.Equal("First", (await repository.GetByIdAsync(user.Id, first.Id, None))?.Title);
        Assert.Equal("Second", (await repository.GetByIdAsync(user.Id, second.Id, None))?.Title);
    }

    [Fact]
    public async Task GetByIdAsync_WhenTaskBelongsToAnotherUser_ReturnsNull()
    {
        var owner = await _database.AddUserAsync("owner@example.com");
        var intruder = await _database.AddUserAsync("intruder@example.com");
        var task = await AddTaskAsync(owner.Id, "Private");
        await AddTaskAsync(intruder.Id, "The intruder's own task");

        await using var db = _database.CreateContext();
        var stored = await new TaskRepository(db).GetByIdAsync(intruder.Id, task.Id, None);

        Assert.Null(stored);
    }

    [Fact]
    public async Task GetByIdAsync_WhenTaskDoesNotExist_ReturnsNull()
    {
        var user = await _database.AddUserAsync();
        await AddTaskAsync(user.Id, "Another task");

        await using var db = _database.CreateContext();
        var stored = await new TaskRepository(db).GetByIdAsync(user.Id, Guid.NewGuid(), None);

        Assert.Null(stored);
    }

    [Fact]
    public async Task ListByUserAsync_ReturnsAllOfTheUsersTasksAndNoOneElses()
    {
        var user = await _database.AddUserAsync("user@example.com");
        var other = await _database.AddUserAsync("other@example.com");
        await AddTaskAsync(user.Id, "Mine");
        await AddTaskAsync(user.Id, "Also mine");
        await AddTaskAsync(other.Id, "Not mine");

        await using var db = _database.CreateContext();
        var tasks = await new TaskRepository(db).ListByUserAsync(user.Id, None);

        Assert.Equal(["Also mine", "Mine"], tasks.Select(task => task.Title).Order());
    }

    [Fact]
    public async Task UpdateAsync_PersistsChangesToThatTaskOnly()
    {
        var user = await _database.AddUserAsync();
        var task = await AddTaskAsync(user.Id, "Old title");
        await AddTaskAsync(user.Id, "Untouched");
        var later = Now.AddHours(1);

        await using (var db = _database.CreateContext())
        {
            var repository = new TaskRepository(db);
            var tracked = await repository.GetByIdAsync(user.Id, task.Id, None);
            tracked!.Update("New title", "Details", TaskItemStatus.Done, null, later);
            await repository.UpdateAsync(tracked, None);
        }

        await using var verification = _database.CreateContext();
        var stored = await verification.Tasks.SingleAsync(item => item.Id == task.Id);

        Assert.Equal("New title", stored.Title);
        Assert.Equal("Details", stored.Description);
        Assert.Equal(TaskItemStatus.Done, stored.Status);
        Assert.Null(stored.DueDate);
        Assert.Equal(Now, stored.CreatedAt);
        Assert.Equal(later, stored.UpdatedAt);
        Assert.Equal("Untouched", (await verification.Tasks.SingleAsync(item => item.Id != task.Id)).Title);
    }

    [Fact]
    public async Task DeleteAsync_RemovesOnlyThatTask()
    {
        var user = await _database.AddUserAsync();
        var task = await AddTaskAsync(user.Id, "To delete");
        await AddTaskAsync(user.Id, "To keep");

        await using (var db = _database.CreateContext())
        {
            var repository = new TaskRepository(db);
            var tracked = await repository.GetByIdAsync(user.Id, task.Id, None);
            await repository.DeleteAsync(tracked!, None);
        }

        await using var verification = _database.CreateContext();
        Assert.Equal(["To keep"], await verification.Tasks.Select(item => item.Title).ToListAsync());
    }

    private async Task<TaskItem> AddTaskAsync(Guid userId, string title)
    {
        var task = TaskItem.Create(userId, title, null, TaskItemStatus.Todo, null, Now);

        await using var db = _database.CreateContext();
        await new TaskRepository(db).AddAsync(task, None);

        return task;
    }
}
