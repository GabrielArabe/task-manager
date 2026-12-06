using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TaskManager.Domain.Entities;
using TaskManager.Infrastructure.Persistence;

namespace TaskManager.Infrastructure.Tests.Persistence;

/// <summary>
/// A real SQL Server database (LocalDB by default), created by running the actual migrations and shared by
/// every data-access test. A stand-in provider would not behave like SQL Server where it matters here:
/// unique-index errors and column types.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    public static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    private static readonly string ConnectionString = new SqlConnectionStringBuilder(
        Environment.GetEnvironmentVariable("TASKMANAGER_TEST_SQLSERVER")
        ?? @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;")
    {
        InitialCatalog = "TaskManager_Tests_Infrastructure",
    }.ConnectionString;

    public TestDatabase()
    {
        using var db = CreateContext();

        db.Database.EnsureDeleted(); // Leftovers from an interrupted run.
        db.Database.Migrate();
    }

    /// <summary>Each call returns a fresh context, so assertions never read from the change tracker.</summary>
    internal AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionString).Options);

    internal void Clear()
    {
        using var db = CreateContext();

        db.Tasks.ExecuteDelete();
        db.Users.ExecuteDelete();
    }

    internal async Task<User> AddUserAsync(string email = "ada@example.com")
    {
        var user = User.Create("Ada", email, "hashed-password", Now);

        await using var db = CreateContext();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        return user;
    }

    public void Dispose()
    {
        using var db = CreateContext();

        db.Database.EnsureDeleted();
    }
}

[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<TestDatabase>
{
    public const string Name = "Database";
}
