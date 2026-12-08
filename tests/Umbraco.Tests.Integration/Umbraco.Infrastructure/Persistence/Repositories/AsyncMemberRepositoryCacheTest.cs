using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Scoping;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Persistence.Repositories;

/// <summary>
///     Runs the member repository against a real cache: the harness registers no cache, which would hide an entry
///     that is served after the member behind it changed.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class AsyncMemberRepositoryCacheTest : UmbracoIntegrationTest
{
    private static readonly DateTime _loginDate = new(2026, 5, 6, 7, 8, 9, DateTimeKind.Utc);

    private IMemberType _memberType = null!;

    private IAsyncMemberRepository Repository => GetRequiredService<IAsyncMemberRepository>();

    private IAppPolicyCache MemberCache => AppCaches.IsolatedCaches.GetOrCreate<IMember>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
        => builder.Services.AddUnique(_ => new AppCaches(
            new DeepCloneAppCache(new ObjectCacheAppCache()),
            NoAppCache.Instance,
            new IsolatedCaches(_ => new DeepCloneAppCache(new ObjectCacheAppCache()))));

    [SetUp]
    public async Task CreateMemberType()
    {
        _memberType = MemberTypeBuilder.CreateSimpleMemberType();
        await GetRequiredService<IMemberTypeService>().CreateAsync(_memberType, Constants.Security.SuperUserKey);
    }

    [Test]
    public async Task GetByUsernameAsync_Serves_The_Member_Cached_Under_The_Key_The_Cache_Refresher_Clears()
    {
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        string cacheKey = RepositoryCacheKeys.GetKey<IMember, string>(CacheKeys.MemberUserNameCachePrefix + "hefty");

        IMember? beforeTheLookup = MemberCache.GetCacheItem<IMember>(cacheKey);
        await WithRepositoryAsync(repository => repository.GetByUsernameAsync("hefty", CancellationToken.None));
        IMember? afterTheLookup = MemberCache.GetCacheItem<IMember>(cacheKey);

        await RenameBehindTheCacheAsync(member.Id, "Renamed behind the cache");
        IMember? cached = await WithRepositoryAsync(repository => repository.GetByUsernameAsync("hefty", CancellationToken.None));
        MemberCache.Clear(cacheKey);
        IMember? afterTheClear = await WithRepositoryAsync(repository => repository.GetByUsernameAsync("hefty", CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(beforeTheLookup, Is.Null, "precondition: saving a member does not cache it by username");
            Assert.That(afterTheLookup?.Key, Is.EqualTo(member.Key));
            Assert.That(cached?.Name, Is.EqualTo("Johnny Hefty"), "the lookup is served from the cache");
            Assert.That(afterTheClear?.Name, Is.EqualTo("Renamed behind the cache"), "clearing that one key is enough to have the member read again");
        });
    }

    [Test]
    public async Task GetByUsernameAsync_After_An_Update_Returns_What_Was_Saved()
    {
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await WithRepositoryAsync(repository => repository.GetByUsernameAsync("hefty", CancellationToken.None));

        member.Name = "Renamed";
        await SaveAsync(member);
        IMember? fetched = await WithRepositoryAsync(repository => repository.GetByUsernameAsync("hefty", CancellationToken.None));

        Assert.That(fetched?.Name, Is.EqualTo("Renamed"));
    }

    [Test]
    public async Task GetByUsernameAsync_After_A_Username_Change_Finds_The_Member_Only_By_Its_New_Username()
    {
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await WithRepositoryAsync(repository => repository.GetByUsernameAsync("hefty", CancellationToken.None));

        member.Username = "renamed";
        await SaveAsync(member);
        (IMember? byThePreviousUsername, IMember? byTheNewUsername) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetByUsernameAsync("hefty", CancellationToken.None),
            await repository.GetByUsernameAsync("renamed", CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(byThePreviousUsername, Is.Null);
            Assert.That(byTheNewUsername?.Key, Is.EqualTo(member.Key));
        });
    }

    [Test]
    public async Task GetByUsernameAsync_In_Another_Case_Shares_The_Cached_Member_And_Is_Not_Served_It_After_A_Change()
    {
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await WithRepositoryAsync(repository => repository.GetByUsernameAsync("HEFTY", CancellationToken.None));
        IMember? cachedForTheStoredUsername = MemberCache.GetCacheItem<IMember>(UsernameCacheKey("hefty"));

        member.Name = "Renamed";
        await SaveAsync(member);
        IMember? afterTheSave = await WithRepositoryAsync(repository => repository.GetByUsernameAsync("HEFTY", CancellationToken.None));

        member.LastLoginDate = _loginDate;
        member.SecurityStamp = "login-stamp";
        await UpdateLoginPropertiesAsync(member);
        IMember? afterTheLoginPropertiesUpdate = await WithRepositoryAsync(repository => repository.GetByUsernameAsync("HEFTY", CancellationToken.None));

        await WithRepositoryAsync(async repository =>
        {
            await repository.DeleteAsync(member, CancellationToken.None);
            return true;
        });
        IMember? afterTheDelete = await WithRepositoryAsync(repository => repository.GetByUsernameAsync("HEFTY", CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(cachedForTheStoredUsername?.Key, Is.EqualTo(member.Key), "a username has one cache entry whatever its case");
            Assert.That(afterTheSave?.Name, Is.EqualTo("Renamed"));
            Assert.That(afterTheLoginPropertiesUpdate?.SecurityStamp, Is.EqualTo("login-stamp"));
            Assert.That(afterTheDelete, Is.Null);
        });
    }

    [Test]
    public async Task GetByUsernameAsync_Caches_The_Member_Under_Its_Own_Username_Not_Under_The_Text_That_Matched_It()
    {
        if (BaseTestDatabase.IsSqlite())
        {
            Assert.Ignore("SQLite matches a username with a trailing space to nothing; SQL Server ignores trailing spaces when it compares.");
        }

        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");

        IMember? matched = await WithRepositoryAsync(repository => repository.GetByUsernameAsync("hefty ", CancellationToken.None));
        IMember? cachedForItsUsername = MemberCache.GetCacheItem<IMember>(UsernameCacheKey("hefty"));
        IMember? cachedForTheText = MemberCache.GetCacheItem<IMember>(UsernameCacheKey("hefty "));

        Assert.Multiple(() =>
        {
            Assert.That(matched?.Key, Is.EqualTo(member.Key), "precondition: the database matches the text to the member");
            Assert.That(cachedForItsUsername?.Key, Is.EqualTo(member.Key), "the entry is where a change to the member clears it");
            Assert.That(cachedForTheText, Is.Null, "the cache refresher clears a member's own username only");
        });
    }

    [Test]
    public async Task GetByUsernameAsync_After_A_Delete_Returns_Null()
    {
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await WithRepositoryAsync(repository => repository.GetByUsernameAsync("hefty", CancellationToken.None));

        await WithRepositoryAsync(async repository =>
        {
            await repository.DeleteAsync(member, CancellationToken.None);
            return true;
        });
        IMember? fetched = await WithRepositoryAsync(repository => repository.GetByUsernameAsync("hefty", CancellationToken.None));

        Assert.That(fetched, Is.Null);
    }

    [Test]
    public async Task GetByUsernameAsync_After_A_Login_Properties_Update_Returns_What_Was_Written()
    {
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await WithRepositoryAsync(repository => repository.GetByUsernameAsync("hefty", CancellationToken.None));

        member.LastLoginDate = _loginDate;
        member.SecurityStamp = "login-stamp";
        await UpdateLoginPropertiesAsync(member);
        IMember? fetched = await WithRepositoryAsync(repository => repository.GetByUsernameAsync("hefty", CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(fetched?.LastLoginDate, Is.EqualTo(_loginDate));
            Assert.That(fetched?.SecurityStamp, Is.EqualTo("login-stamp"));
        });
    }

    [Test]
    public async Task GetAsync_After_A_Login_Properties_Update_Returns_What_Was_Written()
    {
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        IMember login = (await WithRepositoryAsync(repository => repository.GetAsync(member.Key, CancellationToken.None)))!;

        login.LastLoginDate = _loginDate;
        login.SecurityStamp = "login-stamp";
        await UpdateLoginPropertiesAsync(login);
        IMember? fetched = await WithRepositoryAsync(repository => repository.GetAsync(member.Key, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(fetched?.LastLoginDate, Is.EqualTo(_loginDate));
            Assert.That(fetched?.SecurityStamp, Is.EqualTo("login-stamp"));
        });
    }

    [Test]
    public async Task GetAsync_Serves_The_Cached_Member_Until_It_Is_Saved_Or_Deleted()
    {
        Member member = await SaveNewMemberAsync("Johnny Hefty", "hefty");
        await RenameBehindTheCacheAsync(member.Id, "Renamed behind the cache");
        IMember? cached = await WithRepositoryAsync(repository => repository.GetAsync(member.Key, CancellationToken.None));

        IMember other = (await WithRepositoryAsync(repository => repository.GetByUsernameAsync("hefty", CancellationToken.None)))!;
        other.Name = "Renamed";
        await SaveAsync(other);
        IMember? afterTheSave = await WithRepositoryAsync(repository => repository.GetAsync(member.Key, CancellationToken.None));

        await WithRepositoryAsync(async repository =>
        {
            await repository.DeleteAsync(other, CancellationToken.None);
            return true;
        });
        (IMember? afterTheDelete, bool exists) = await WithRepositoryAsync(async repository =>
        (
            await repository.GetAsync(member.Key, CancellationToken.None),
            await repository.ExistsAsync(member.Key, CancellationToken.None)));

        Assert.Multiple(() =>
        {
            Assert.That(cached?.Name, Is.EqualTo("Johnny Hefty"), "a member is cached by its key when it is saved");
            Assert.That(afterTheSave?.Name, Is.EqualTo("Renamed"));
            Assert.That(afterTheDelete, Is.Null);
            Assert.That(exists, Is.False);
        });
    }

    private static string UsernameCacheKey(string username) =>
        RepositoryCacheKeys.GetKey<IMember, string>(CacheKeys.MemberUserNameCachePrefix + username);

    private async Task<Member> SaveNewMemberAsync(string name, string username)
    {
        Member member = MemberBuilder.CreateSimpleMember(_memberType, name, $"{username}@example.com", "secret", username);
        await SaveAsync(member);
        return member;
    }

    private Task SaveAsync(IMember member) =>
        WithRepositoryAsync(async repository =>
        {
            await repository.SaveAsync(member, CancellationToken.None);
            return true;
        });

    private Task UpdateLoginPropertiesAsync(IMember member) =>
        WithRepositoryAsync(async repository =>
        {
            await repository.UpdateLoginPropertiesAsync(member, CancellationToken.None);
            return true;
        });

    private async Task RenameBehindTheCacheAsync(int nodeId, string name)
    {
        IEFCoreScopeAccessor<UmbracoDbContext> scopeAccessor = GetRequiredService<IEFCoreScopeAccessor<UmbracoDbContext>>();
        using IEFCoreScope<UmbracoDbContext> scope = NewScopeProvider.CreateScope();
        await scopeAccessor.AmbientScope!.ExecuteWithContextAsync(db => db.Nodes
            .Where(node => node.NodeId == nodeId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(node => node.Text, name)));
        scope.Complete();
    }

    private async Task<T> WithRepositoryAsync<T>(Func<IAsyncMemberRepository, Task<T>> action)
    {
        using IEFCoreScope<UmbracoDbContext> scope = NewScopeProvider.CreateScope();
        T result = await action(Repository);
        scope.Complete();
        return result;
    }
}
