using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Hosting;

namespace TaskManager.Api.Tests.Integration;

public class ApiFactory : WebApplicationFactory<Program>
{
    public const string SigningKey = "integration-tests-signing-key-0123456789";
    public const string Issuer = "TaskManager.Api.Tests";
    public const string Audience = "TaskManager.Web.Tests";

    private static readonly SqlConnectionStringBuilder SqlServer = new(
        Environment.GetEnvironmentVariable("TASKMANAGER_TEST_SQLSERVER")
        ?? @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;");

    private readonly string _databaseName;
    private readonly string _environment;

    public ApiFactory()
        : this("TaskManager_Tests_Api", "Testing")
    {
    }

    protected ApiFactory(string databaseName, string environment)
    {
        _databaseName = databaseName;
        _environment = environment;

        DropDatabase(); // Leftovers from an interrupted run.
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connectionString = new SqlConnectionStringBuilder(SqlServer.ConnectionString) { InitialCatalog = _databaseName };

        builder.UseEnvironment(_environment);
        builder.UseSetting("ConnectionStrings:Default", connectionString.ConnectionString);
        builder.UseSetting("Jwt:Key", SigningKey);
        builder.UseSetting("Jwt:Issuer", Issuer);
        builder.UseSetting("Jwt:Audience", Audience);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            DropDatabase();
        }
    }

    private void DropDatabase()
    {
        var master = new SqlConnectionStringBuilder(SqlServer.ConnectionString) { InitialCatalog = "master" };

        using var connection = new SqlConnection(master.ConnectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = $"""
            IF DB_ID('{_databaseName}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{_databaseName}];
            END
            """;
        command.ExecuteNonQuery();
    }
}

public sealed class DevelopmentApiFactory() : ApiFactory("TaskManager_Tests_Api_Development", Environments.Development);

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}
