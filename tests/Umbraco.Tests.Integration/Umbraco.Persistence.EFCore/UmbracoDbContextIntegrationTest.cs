using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Persistence.EFCore;
using Umbraco.Cms.Persistence.EFCore.Composition;
using Umbraco.Cms.Persistence.EFCore.Sqlite;
using Umbraco.Cms.Persistence.EFCore.SqlServer;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Persistence.EFCore;

/// <summary>
/// Base class for tests that use <see cref="UmbracoDbContext" />.
/// Registers the EF Core services and creates the EF Core tables, as a clean install does.
/// </summary>
internal abstract class UmbracoDbContextIntegrationTest : UmbracoIntegrationTest
{
    protected IDbContextFactory<UmbracoDbContext> DbContextFactory => GetRequiredService<IDbContextFactory<UmbracoDbContext>>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        new UmbracoEFCoreComposer().Compose(builder);
        new EFCoreSqliteComposer().Compose(builder);
        new EFCoreSqlServerComposer().Compose(builder);
    }

    [SetUp]
    public async Task CreateEFCoreTablesAsync()
    {
        // The test setup sets the test database on IOptionsMonitor<ConnectionStrings>, but the EF Core migration
        // executor selects the migration provider from IOptions<ConnectionStrings>.
        ConnectionStrings testConnectionStrings = GetRequiredService<IOptionsMonitor<ConnectionStrings>>().CurrentValue;
        ConnectionStrings connectionStrings = GetRequiredService<IOptions<ConnectionStrings>>().Value;
        connectionStrings.ConnectionString = testConnectionStrings.ConnectionString;
        connectionStrings.ProviderName = testConnectionStrings.ProviderName;

        await GetRequiredService<IEFCoreMigrationExecutor>().ExecuteAllMigrationsAsync();
    }
}
