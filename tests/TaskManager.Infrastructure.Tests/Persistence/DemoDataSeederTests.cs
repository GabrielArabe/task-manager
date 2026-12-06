using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using TaskManager.Domain.Enums;
using TaskManager.Infrastructure.Authentication;
using TaskManager.Infrastructure.Persistence;

namespace TaskManager.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "SqlServer")]
public sealed class DemoDataSeederTests
{
    private readonly TestDatabase _database;
    private readonly PasswordHasher _passwordHasher = new();
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(TestDatabase.Now));

    public DemoDataSeederTests(TestDatabase database)
    {
        _database = database;
        _database.Clear();
    }

    [Fact]
    public async Task SeedAsync_OnEmptyDatabase_CreatesTheDemoAccount()
    {
        await SeedAsync();

        await using var db = _database.CreateContext();
        var user = await db.Users.SingleAsync();

        Assert.Equal(DemoDataSeeder.DemoEmail, user.Email);
        Assert.True(_passwordHasher.Verify(user.PasswordHash, DemoDataSeeder.DemoPassword));
    }

    [Fact]
    public async Task SeedAsync_OnEmptyDatabase_CreatesOverdueUndatedAndFinishedTasks()
    {
        var today = DateOnly.FromDateTime(TestDatabase.Now);

        await SeedAsync();

        await using var db = _database.CreateContext();
        var tasks = await db.Tasks.ToListAsync();

        Assert.Contains(tasks, task => task.Status != TaskItemStatus.Done && task.DueDate < today);
        Assert.Contains(tasks, task => task.DueDate is null);
        Assert.Contains(tasks, task => task.Status == TaskItemStatus.Done);
    }

    [Fact]
    public async Task SeedAsync_WhenUsersAlreadyExist_DoesNothing()
    {
        await _database.AddUserAsync("ada@example.com");

        await SeedAsync();

        await using var db = _database.CreateContext();
        Assert.Equal("ada@example.com", (await db.Users.SingleAsync()).Email);
        Assert.False(await db.Tasks.AnyAsync());
    }

    [Fact]
    public async Task SeedAsync_CalledTwice_DoesNotDuplicateData()
    {
        await SeedAsync();
        var tasksAfterFirstRun = await CountTasksAsync();

        await SeedAsync();

        await using var db = _database.CreateContext();
        Assert.Equal(1, await db.Users.CountAsync());
        Assert.Equal(tasksAfterFirstRun, await CountTasksAsync());
    }

    private async Task SeedAsync()
    {
        await using var db = _database.CreateContext();
        await new DemoDataSeeder(db, _passwordHasher, _timeProvider).SeedAsync();
    }

    private async Task<int> CountTasksAsync()
    {
        await using var db = _database.CreateContext();
        return await db.Tasks.CountAsync();
    }
}
