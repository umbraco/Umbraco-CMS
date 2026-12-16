using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Scoping;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Persistence.Repositories;

/// <summary>
///     Runs the member group repository against a real cache: the harness registers no cache, which would hide a
///     policy whose writes land under a different key than its reads.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class MemberGroupRepositoryCacheTest : UmbracoIntegrationTest
{
    private IMemberGroupRepository Repository => GetRequiredService<IMemberGroupRepository>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
        => builder.Services.AddUnique(_ => new AppCaches(
            new DeepCloneAppCache(new ObjectCacheAppCache()),
            NoAppCache.Instance,
            new IsolatedCaches(_ => new DeepCloneAppCache(new ObjectCacheAppCache()))));

    [Test]
    public async Task GetAsync_After_DeleteAsync_Returns_Null()
    {
        IMemberGroup group = await CreateGroupAsync("Editors");
        await WithRepositoryAsync(repository => repository.GetAsync(group.Key, CancellationToken.None));

        await WithRepositoryAsync(repository => repository.DeleteAsync(group, CancellationToken.None));

        (IMemberGroup? fetched, bool exists) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetAsync(group.Key, CancellationToken.None),
            await repository.ExistsAsync(group.Key, CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(fetched, Is.Null);
            Assert.That(exists, Is.False);
        });
    }

    [Test]
    public async Task GetAsync_After_A_Save_Through_Another_Entity_Instance_Returns_The_New_Name()
    {
        IMemberGroup group = await CreateGroupAsync("Editors");
        await WithRepositoryAsync(repository => repository.GetAsync(group.Key, CancellationToken.None));

        IMemberGroup other = (await WithRepositoryAsync(repository => repository.GetAllAsync(CancellationToken.None))).Single();
        other.Name = "Authors";
        await WithRepositoryAsync(repository => repository.SaveAsync(other, CancellationToken.None));

        IMemberGroup? fetched = await WithRepositoryAsync(repository => repository.GetAsync(group.Key, CancellationToken.None));

        Assert.That(fetched!.Name, Is.EqualTo("Authors"));
    }

    [Test]
    public async Task GetByNameAsync_Serves_The_Cached_Group_Until_The_Isolated_Cache_Is_Cleared()
    {
        IMemberGroup group = await CreateGroupAsync("Editors");
        await WithRepositoryAsync(repository => repository.GetByNameAsync("Editors", CancellationToken.None));
        await ExecuteAsync(db => db.Nodes.Where(node => node.NodeId == group.Id).ExecuteDeleteAsync());

        IMemberGroup? cached = await WithRepositoryAsync(repository => repository.GetByNameAsync("Editors", CancellationToken.None));
        AppCaches.IsolatedCaches.ClearCache<IMemberGroup>();
        IMemberGroup? afterClear = await WithRepositoryAsync(repository => repository.GetByNameAsync("Editors", CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(cached, Is.Not.Null, "the name lookup is served from the isolated cache, as the cache refresher expects");
            Assert.That(afterClear, Is.Null);
        });
    }

    [Test]
    public async Task GetByNamesAsync_Reads_The_Database_Even_When_The_Name_Is_Cached()
    {
        IMemberGroup group = await CreateGroupAsync("Editors");
        await WithRepositoryAsync(repository => repository.GetByNameAsync("Editors", CancellationToken.None));
        await ExecuteAsync(db => db.Nodes.Where(node => node.NodeId == group.Id).ExecuteDeleteAsync());

        IEnumerable<IMemberGroup> byNames = await WithRepositoryAsync(repository => repository.GetByNamesAsync(["Editors"], CancellationToken.None));

        Assert.That(byNames, Is.Empty, "a caller deciding whether a role exists must not be answered from the name cache");
    }

    [Test]
    public async Task GetByNameAsync_After_The_Repository_Deletes_Or_Renames_The_Group_Does_Not_Serve_It()
    {
        IMemberGroup deleted = await CreateGroupAsync("Editors");
        IMemberGroup renamed = await CreateGroupAsync("Authors");

        (IMemberGroup? afterDelete, IMemberGroup? afterRename) = await WithRepositoryAsync(async repository =>
        {
            await repository.GetByNameAsync("Editors", CancellationToken.None);
            await repository.GetByNameAsync("Authors", CancellationToken.None);

            await repository.DeleteAsync(deleted, CancellationToken.None);
            renamed.Name = "Writers";
            await repository.SaveAsync(renamed, CancellationToken.None);

            return (
                await repository.GetByNameAsync("Editors", CancellationToken.None),
                await repository.GetByNameAsync("Authors", CancellationToken.None));
        });

        Assert.Multiple(() =>
        {
            Assert.That(afterDelete, Is.Null, "a group the repository deleted is not served by name in the same scope");
            Assert.That(afterRename, Is.Null, "a group the repository renamed is not served under its old name");
        });
    }

    [Test]
    public async Task GetByNameAsync_Does_Not_Serve_A_Group_Read_By_Name_In_A_Scope_That_Rolled_Back()
    {
        using (NewScopeProvider.CreateScope())
        {
            await Repository.SaveAsync(new MemberGroup { Name = "Editors", CreatorId = -1 }, CancellationToken.None);
            await Repository.GetByNameAsync("Editors", CancellationToken.None);
        }

        IMemberGroup? afterRollback = await WithRepositoryAsync(repository => repository.GetByNameAsync("Editors", CancellationToken.None));

        Assert.That(afterRollback, Is.Null);
    }

    [Test]
    public async Task GetByNameAsync_Does_Not_Serve_A_Group_Read_By_Name_In_A_Core_Scope_That_Rolled_Back()
    {
        var scopeProvider = GetRequiredService<ICoreScopeProvider>();
        using (scopeProvider.CreateCoreScope())
        {
            await Repository.SaveAsync(new MemberGroup { Name = "Editors", CreatorId = -1 }, CancellationToken.None);
            await Repository.GetByNameAsync("Editors", CancellationToken.None);
        }

        using ICoreScope scope = scopeProvider.CreateCoreScope();
        IMemberGroup? afterRollback = await Repository.GetByNameAsync("Editors", CancellationToken.None);
        scope.Complete();

        Assert.That(afterRollback, Is.Null);
    }

    [Test]
    public async Task GetByNameAsync_Does_Not_Serve_A_Group_Read_By_Name_In_A_Nested_Scope_Whose_Outer_Scope_Rolled_Back()
    {
        using (NewScopeProvider.CreateScope())
        {
            using (IEFCoreScope<UmbracoDbContext> inner = NewScopeProvider.CreateScope())
            {
                await Repository.SaveAsync(new MemberGroup { Name = "Editors", CreatorId = -1 }, CancellationToken.None);
                await Repository.GetByNameAsync("Editors", CancellationToken.None);
                inner.Complete();
            }
        }

        IMemberGroup? afterRollback = await WithRepositoryAsync(repository => repository.GetByNameAsync("Editors", CancellationToken.None));

        Assert.That(afterRollback, Is.Null);
    }

    [Test]
    public async Task GetByNameAsync_Does_Not_Serve_A_Group_Read_By_Name_And_Then_Deleted_In_One_Scope()
    {
        IMemberGroup group = await CreateGroupAsync("Editors");

        await WithRepositoryAsync(async repository =>
        {
            await repository.GetByNameAsync("Editors", CancellationToken.None);
            await repository.DeleteAsync(group, CancellationToken.None);
        });

        IMemberGroup? afterDelete = await WithRepositoryAsync(repository => repository.GetByNameAsync("Editors", CancellationToken.None));

        Assert.That(afterDelete, Is.Null);
    }

    [Test]
    public async Task GetByNameAsync_Keeps_A_Group_Saved_In_An_Open_Core_Scope_Out_Of_The_Global_Cache()
    {
        using ICoreScope scope = GetRequiredService<ICoreScopeProvider>().CreateCoreScope();
        await Repository.SaveAsync(new MemberGroup { Name = "Editors", CreatorId = -1 }, CancellationToken.None);
        IMemberGroup? inScope = await Repository.GetByNameAsync("Editors", CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(inScope, Is.Not.Null);
            Assert.That(GetGlobalNameCacheEntry("Editors"), Is.Null);
        });
    }

    [Test]
    public async Task GetByNameAsync_Clears_The_Cached_Name_Of_A_Renamed_Group_When_The_Scope_Completes()
    {
        IMemberGroup group = await CreateGroupAsync("Editors");
        await WithRepositoryAsync(repository => repository.GetByNameAsync("Editors", CancellationToken.None));

        IMemberGroup? cachedWhileOpen;
        using (IEFCoreScope<UmbracoDbContext> scope = NewScopeProvider.CreateScope())
        {
            group.Name = "Writers";
            await Repository.SaveAsync(group, CancellationToken.None);
            cachedWhileOpen = GetGlobalNameCacheEntry("Editors");
            scope.Complete();
        }

        Assert.Multiple(() =>
        {
            Assert.That(cachedWhileOpen, Is.Not.Null, "other scopes keep reading the committed name until the rename commits");
            Assert.That(GetGlobalNameCacheEntry("Editors"), Is.Null);
        });
    }

    [Test]
    public async Task GetByNameAsync_Caches_Each_Group_Read_By_Name_In_The_Cache_Of_The_Scope_That_Read_It()
    {
        await CreateGroupAsync("Editors");
        await CreateGroupAsync("Writers");

        using (IEFCoreScope<UmbracoDbContext> outer = NewScopeProvider.CreateScope())
        {
            await Repository.GetByNameAsync("Editors", CancellationToken.None);
            using (IEFCoreScope<UmbracoDbContext> inner = NewScopeProvider.CreateScope(RepositoryCacheMode.Scoped))
            {
                await Repository.GetByNameAsync("Writers", CancellationToken.None);
                inner.Complete();
            }

            outer.Complete();
        }

        Assert.Multiple(() =>
        {
            Assert.That(GetGlobalNameCacheEntry("Editors"), Is.Not.Null);
            Assert.That(GetGlobalNameCacheEntry("Writers"), Is.Null);
        });
    }

    private IMemberGroup? GetGlobalNameCacheEntry(string name) =>
        GetRequiredService<AppCaches>().IsolatedCaches.GetOrCreate<IMemberGroup>()
            .GetCacheItem<IMemberGroup>(typeof(IMemberGroup).FullName + "." + name);

    private async Task<IMemberGroup> CreateGroupAsync(string name)
    {
        var group = new MemberGroup { Name = name, CreatorId = -1 };
        await WithRepositoryAsync(repository => repository.SaveAsync(group, CancellationToken.None));
        return group;
    }

    private Task WithRepositoryAsync(Func<IMemberGroupRepository, Task> action) =>
        WithRepositoryAsync(async repository =>
        {
            await action(repository);
            return true;
        });

    private async Task<T> WithRepositoryAsync<T>(Func<IMemberGroupRepository, Task<T>> action)
    {
        using IEFCoreScope<UmbracoDbContext> scope = NewScopeProvider.CreateScope();
        T result = await action(Repository);
        scope.Complete();
        return result;
    }

    private async Task<T> ExecuteAsync<T>(Func<UmbracoDbContext, Task<T>> action)
    {
        var scopeAccessor = GetRequiredService<IEFCoreScopeAccessor<UmbracoDbContext>>();
        using IEFCoreScope<UmbracoDbContext> scope = NewScopeProvider.CreateScope();
        T result = await scopeAccessor.AmbientScope!.ExecuteWithContextAsync(action);
        scope.Complete();
        return result;
    }
}
