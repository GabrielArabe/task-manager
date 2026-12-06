using TaskManager.Application.Exceptions;
using TaskManager.Domain.Entities;
using TaskManager.Infrastructure.Persistence.Repositories;

namespace TaskManager.Infrastructure.Tests.Persistence;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "SqlServer")]
public sealed class UserRepositoryTests
{
    private static readonly CancellationToken None = CancellationToken.None;

    private readonly TestDatabase _database;

    public UserRepositoryTests(TestDatabase database)
    {
        _database = database;
        _database.Clear();
    }

    [Fact]
    public async Task AddAsync_PersistsTheUser()
    {
        var user = User.Create("Ada Lovelace", "ada@example.com", "hashed-password", TestDatabase.Now);

        await using (var db = _database.CreateContext())
        {
            await new UserRepository(db).AddAsync(user, None);
        }

        await using var verification = _database.CreateContext();
        var stored = await new UserRepository(verification).GetByIdAsync(user.Id, None);

        Assert.NotNull(stored);
        Assert.Equal("Ada Lovelace", stored.Name);
        Assert.Equal("ada@example.com", stored.Email);
        Assert.Equal("hashed-password", stored.PasswordHash);
        Assert.Equal(TestDatabase.Now, stored.CreatedAt);
    }

    [Fact]
    public async Task AddAsync_WhenEmailIsAlreadyStored_ThrowsEmailAlreadyRegistered()
    {
        await _database.AddUserAsync("ada@example.com");
        var duplicate = User.Create("Another Ada", "ada@example.com", "hashed-password", TestDatabase.Now);

        await using var db = _database.CreateContext();

        await Assert.ThrowsAsync<EmailAlreadyRegisteredException>(() => new UserRepository(db).AddAsync(duplicate, None));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsTheRequestedUser()
    {
        var ada = await _database.AddUserAsync("ada@example.com");
        var grace = await _database.AddUserAsync("grace@example.com");

        await using var db = _database.CreateContext();
        var repository = new UserRepository(db);

        Assert.Equal("ada@example.com", (await repository.GetByIdAsync(ada.Id, None))?.Email);
        Assert.Equal("grace@example.com", (await repository.GetByIdAsync(grace.Id, None))?.Email);
    }

    [Fact]
    public async Task GetByIdAsync_WhenUserDoesNotExist_ReturnsNull()
    {
        await _database.AddUserAsync("ada@example.com");

        await using var db = _database.CreateContext();

        Assert.Null(await new UserRepository(db).GetByIdAsync(Guid.NewGuid(), None));
    }

    [Fact]
    public async Task GetByEmailAsync_ReturnsTheUserWithThatEmail()
    {
        var ada = await _database.AddUserAsync("ada@example.com");
        var grace = await _database.AddUserAsync("grace@example.com");

        await using var db = _database.CreateContext();
        var repository = new UserRepository(db);

        Assert.Equal(ada.Id, (await repository.GetByEmailAsync("ada@example.com", None))?.Id);
        Assert.Equal(grace.Id, (await repository.GetByEmailAsync("grace@example.com", None))?.Id);
    }

    [Fact]
    public async Task GetByEmailAsync_WhenNoUserHasThatEmail_ReturnsNull()
    {
        await _database.AddUserAsync("ada@example.com");

        await using var db = _database.CreateContext();

        Assert.Null(await new UserRepository(db).GetByEmailAsync("nobody@example.com", None));
    }

    [Fact]
    public async Task EmailExistsAsync_IsTrueOnlyForStoredEmails()
    {
        await _database.AddUserAsync("ada@example.com");

        await using var db = _database.CreateContext();
        var repository = new UserRepository(db);

        Assert.True(await repository.EmailExistsAsync("ada@example.com", None));
        Assert.False(await repository.EmailExistsAsync("nobody@example.com", None));
    }
}
