using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using OpenIddict.Abstractions;
using OpenIddict.EntityFrameworkCore.Models;
using Umbraco.Cms.Infrastructure.BackgroundJobs.Jobs.DistributedJobs;
using Umbraco.Cms.Persistence.EFCore;
using Umbraco.Cms.Tests.Common.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Persistence.EFCore.OpenIddict;

/// <summary>
/// Tests for https://github.com/umbraco/Umbraco-CMS/issues/25146.
/// The OpenIddict token prune query filters on the token creation date, so the tokens table needs an index on it.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class OpenIddictTokenPruneTests : UmbracoDbContextIntegrationTest
{
    [Test]
    public async Task Model_Has_An_Index_On_Token_CreationDate()
    {
        await using UmbracoDbContext context = await DbContextFactory.CreateDbContextAsync();

        IEntityType? tokenEntityType = context.Model.FindEntityType(typeof(OpenIddictEntityFrameworkCoreToken));
        Assert.That(tokenEntityType, Is.Not.Null);

        var hasCreationDateIndex = tokenEntityType!.GetIndexes()
            .Any(index => index.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(OpenIddictEntityFrameworkCoreToken.CreationDate)]));
        Assert.That(hasCreationDateIndex, Is.True);
    }

    /// <summary>
    /// EF Core refuses to migrate when the model differs from the migrations, so the model snapshot and the
    /// migrations for the database provider under test must match the model.
    /// </summary>
    [Test]
    public async Task Model_Has_No_Pending_Changes()
    {
        await using UmbracoDbContext context = await DbContextFactory.CreateDbContextAsync();

        Assert.That(context.Database.HasPendingModelChanges(), Is.False);
    }

    [Test]
    public async Task Cleanup_Job_Prunes_Old_Expired_Tokens_And_Keeps_The_Others()
    {
        DateTime now = DateTime.UtcNow;
        var oldExpiredToken = CreateToken(creationDate: now.AddDays(-8), expirationDate: now.AddDays(-8));
        var oldValidToken = CreateToken(creationDate: now.AddDays(-8), expirationDate: now.AddDays(1));
        var newExpiredToken = CreateToken(creationDate: now.AddHours(-2), expirationDate: now.AddHours(-1));

        await using (UmbracoDbContext context = await DbContextFactory.CreateDbContextAsync())
        {
            context.Set<OpenIddictEntityFrameworkCoreToken>().AddRange(oldExpiredToken, oldValidToken, newExpiredToken);
            await context.SaveChangesAsync();
        }

        var job = new OpenIddictCleanupJob(GetRequiredService<ILogger<OpenIddictCleanupJob>>(), Services);
        await job.ExecuteAsync();

        await using (UmbracoDbContext context = await DbContextFactory.CreateDbContextAsync())
        {
            List<string?> remainingTokenIds = await context.Set<OpenIddictEntityFrameworkCoreToken>()
                .Select(token => token.Id)
                .ToListAsync();

            Assert.That(remainingTokenIds, Is.EquivalentTo(new[] { oldValidToken.Id, newExpiredToken.Id }));
        }
    }

    private static OpenIddictEntityFrameworkCoreToken CreateToken(DateTime creationDate, DateTime expirationDate)
        => new()
        {
            CreationDate = creationDate,
            ExpirationDate = expirationDate,
            Status = OpenIddictConstants.Statuses.Valid,
            Type = OpenIddictConstants.TokenTypeHints.RefreshToken,
        };
}
