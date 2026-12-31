using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Umbraco.Cms.Persistence.EFCore.Scoping;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Persistence.EFCore.DbContext;

/// <summary>
/// Tests for https://github.com/umbraco/Umbraco-CMS/issues/22131
/// AddUmbracoDbContext with shareUmbracoConnection: false should use its own connection.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest, Logger = UmbracoTestOptions.Logger.Console)]
public class SeparateDbContextConnectionTests : UmbracoIntegrationTest
{
    private static readonly string _dbFilePath =
        Path.Combine(Path.GetTempPath(), $"separate-test-{Guid.NewGuid():N}.db");

    private IEFCoreScopeProvider<SeparateDbContext> EfCoreScopeProvider =>
        GetRequiredService<IEFCoreScopeProvider<SeparateDbContext>>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.Services.AddUmbracoDbContext<SeparateDbContext>(
            (_, options, _, _) =>
            {
                options.UseSqlite($"Data Source={_dbFilePath}");
            },
            shareUmbracoConnection: false);
    }

    [OneTimeTearDown]
    public void CleanUp()
    {
        if (File.Exists(_dbFilePath))
        {
            File.Delete(_dbFilePath);
        }
    }

    /// <summary>
    /// Verifies that a DbContext registered with shareUmbracoConnection: false
    /// uses its own configured connection string, not the Umbraco main database connection.
    /// Before the fix, EFCoreScope.InitializeDatabase() unconditionally called
    /// SetDbConnection(transaction?.Connection) which forced the NPoco connection
    /// onto the DbContext, overriding the configured connection string.
    /// </summary>
    [Test]
    public async Task Scope_Uses_Own_Connection_When_ShareUmbracoConnection_Is_False()
    {
        using IEFCoreScope<SeparateDbContext> scope = EfCoreScopeProvider.CreateScope();

        await scope.ExecuteWithContextAsync<Task>(async db =>
        {
            var connectionString = db.Database.GetConnectionString();
            Assert.That(
                connectionString,
                Does.Contain(_dbFilePath),
                "The DbContext should use its own configured connection string, " +
                "not the Umbraco main database connection.");
        });

        scope.Complete();
    }

    /// <summary>
    /// Verifies that a DbContext registered with shareUmbracoConnection: false
    /// can create and query its own tables independently of the Umbraco database.
    /// </summary>
    [Test]
    public async Task Scope_Can_Create_And_Query_Own_Tables()
    {
        using IEFCoreScope<SeparateDbContext> scope = EfCoreScopeProvider.CreateScope();

        await scope.ExecuteWithContextAsync<Task>(async db =>
        {
            await db.Database.ExecuteSqlRawAsync(
                "DROP TABLE IF EXISTS TestItems");
            await db.Database.ExecuteSqlRawAsync(
                "CREATE TABLE TestItems (Id INTEGER PRIMARY KEY, Name TEXT)");
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO TestItems (Id, Name) VALUES (1, 'test')");
            var name = await db.Database.ExecuteScalarAsync<string>(
                "SELECT Name FROM TestItems WHERE Id = 1");
            Assert.That(name, Is.EqualTo("test"));
        });

        scope.Complete();
    }

    [Test]
    public async Task Disposing_Scope_Asynchronously_Commits_When_Completed_And_Otherwise_Rolls_Back()
    {
        await using (IEFCoreScope<SeparateDbContext> scope = EfCoreScopeProvider.CreateScope())
        {
            await scope.ExecuteWithContextAsync<Task>(async db =>
            {
                await db.Database.ExecuteSqlRawAsync("DROP TABLE IF EXISTS AsyncDisposeItems");
                await db.Database.ExecuteSqlRawAsync("CREATE TABLE AsyncDisposeItems (Id INTEGER PRIMARY KEY, Name TEXT)");
                await db.Database.ExecuteSqlRawAsync("INSERT INTO AsyncDisposeItems (Id, Name) VALUES (1, 'completed')");
            });
            scope.Complete();
        }

        await using (IEFCoreScope<SeparateDbContext> scope = EfCoreScopeProvider.CreateScope())
        {
            await scope.ExecuteWithContextAsync<Task>(async db =>
                await db.Database.ExecuteSqlRawAsync("INSERT INTO AsyncDisposeItems (Id, Name) VALUES (2, 'not completed')"));
        }

        await using (IEFCoreScope<SeparateDbContext> scope = EfCoreScopeProvider.CreateScope())
        {
            await scope.ExecuteWithContextAsync<Task>(async db =>
            {
                var names = await db.Database.SqlQueryRaw<string>("SELECT Name AS Value FROM AsyncDisposeItems").ToListAsync();
                Assert.That(names, Has.Count.EqualTo(1).And.Contains("completed"));
            });
            scope.Complete();
        }
    }

    internal class SeparateDbContext : Microsoft.EntityFrameworkCore.DbContext
    {
        public SeparateDbContext(DbContextOptions<SeparateDbContext> options)
            : base(options)
        {
        }
    }
}
