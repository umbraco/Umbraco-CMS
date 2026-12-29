// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations.Install;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.Mappers;
using Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Cms.Infrastructure.Serialization;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Persistence.Repositories;

[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest, WithApplication = true, Logger = UmbracoTestOptions.Logger.Console)]
internal sealed class UserRepositoryTest : UmbracoIntegrationTest
{
    private IDocumentRepository DocumentRepository => GetRequiredService<IDocumentRepository>();

    private IContentTypeRepository ContentTypeRepository => GetRequiredService<IContentTypeRepository>();

    private IMediaTypeRepository MediaTypeRepository => GetRequiredService<IMediaTypeRepository>();

    private IMediaRepository MediaRepository => GetRequiredService<IMediaRepository>();
    private IEnumerable<IPermissionMapper> PermissionMappers => GetRequiredService<IEnumerable<IPermissionMapper>>();

    private IAppPolicyCache AppPolicyCache => GetRequiredService<IAppPolicyCache>();

    private UserRepository CreateRepository(ICoreScopeProvider provider)
        => CreateRepository(provider, AppCaches.Disabled, Mock.Of<IRepositoryCacheVersionService>(), Mock.Of<ICacheSyncService>());

    private UserRepository CreateRepository(
        ICoreScopeProvider provider,
        AppCaches appCaches,
        IRepositoryCacheVersionService cacheVersionService,
        ICacheSyncService cacheSyncService)
    {
        var accessor = (IScopeAccessor)provider;
        var mockRuntimeState = CreateMockRuntimeState(RuntimeLevel.Run);

        var repository = new UserRepository(
            accessor,
            appCaches,
            LoggerFactory.CreateLogger<UserRepository>(),
            Mappers,
            Options.Create(GlobalSettings),
            Options.Create(new SecuritySettings()),
            new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory()),
            mockRuntimeState.Object,
            cacheVersionService,
            PermissionMappers,
            cacheSyncService);
        return repository;
    }

    private static Mock<IRuntimeState> CreateMockRuntimeState(RuntimeLevel runtimeLevel)
    {
        var mockRuntimeState = new Mock<IRuntimeState>();
        mockRuntimeState.SetupGet(x => x.Level).Returns(runtimeLevel);
        return mockRuntimeState;
    }

    private UserGroupRepository CreateUserGroupRepository(ICoreScopeProvider provider)
    {
        var accessor = (IScopeAccessor)provider;
        return new UserGroupRepository(
            accessor,
            AppCaches.Disabled,
            LoggerFactory.CreateLogger<UserGroupRepository>(),
            LoggerFactory,
            ShortStringHelper,
            PermissionMappers,
            Mock.Of<IRepositoryCacheVersionService>(),
            Mock.Of<ICacheSyncService>());
    }

    [Test]
    public void Can_Perform_Add_On_UserRepository()
    {
        // Arrange
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);

            var user = UserBuilderInstance.Build();

            // Act
            repository.Save(user);

            // Assert
            Assert.That(user.HasIdentity, Is.True);
        }
    }

    [Test]
    public void Can_Perform_Multiple_Adds_On_UserRepository()
    {
        // Arrange
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);

            var user1 = UserBuilderInstance.WithSuffix("1").Build();
            var use2 = UserBuilderInstance.WithSuffix("2").Build();

            // Act
            repository.Save(user1);

            repository.Save(use2);

            // Assert
            Assert.That(user1.HasIdentity, Is.True);
            Assert.That(use2.HasIdentity, Is.True);
        }
    }

    [Test]
    public void Can_Verify_Fresh_Entity_Is_Not_Dirty()
    {
        // Arrange
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);

            var user = UserBuilderInstance.WithoutIdentity().Build();
            repository.Save(user);

            // Act
            var resolved = repository.Get(user.Key);
            var dirty = ((User)resolved).IsDirty();

            // Assert
            Assert.That(dirty, Is.False);
        }
    }

    [Test]
    public void Can_Perform_Delete_On_UserRepository()
    {
        // Arrange
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);

            var user = UserBuilderInstance.Build();

            // Act
            repository.Save(user);

            var id = user.Key;

            var mockRuntimeState = CreateMockRuntimeState(RuntimeLevel.Run);

            var repository2 = new UserRepository(
                (IScopeAccessor)provider,
                AppCaches.Disabled,
                LoggerFactory.CreateLogger<UserRepository>(),
                Mock.Of<IMapperCollection>(),
                Options.Create(GlobalSettings),
                Options.Create(new SecuritySettings()),
                new SystemTextJsonSerializer(new DefaultJsonSerializerEncoderFactory()),
                mockRuntimeState.Object,
                Mock.Of<IRepositoryCacheVersionService>(),
                PermissionMappers,
                Mock.Of<ICacheSyncService>());

            repository2.Delete(user);

            var resolved = repository2.Get(id);

            // Assert
            Assert.That(resolved, Is.Null);
        }
    }

    [Test]
    public async Task Can_Delete_User_Referenced_By_Content()
    {
        // Arrange: a user that has never logged in, but that content was saved and published as.
        var userService = GetRequiredService<IUserService>();
        var contentTypeService = GetRequiredService<IContentTypeService>();
        var contentService = GetRequiredService<IContentService>();

        var user = UserBuilderInstance.Build();
        userService.Save(user);

        var contentType = ContentTypeBuilder.CreateBasicContentType();
        contentType.AllowedAsRoot = true;
        contentType.Variations = ContentVariation.Culture;
        await contentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var content = new Content("Imported page", Constants.System.Root, contentType);
        content.SetCultureName("Imported page", "en-US");
        contentService.Save(content, user.Id);
        contentService.Publish(content, ["en-US"], user.Id);

        // The content service leaves the user of a culture variation empty, so it is set directly.
        using (var scope = ScopeProvider.CreateScope())
        {
            var database = ScopeAccessor.AmbientScope.Database;
            database.Execute(database.SqlContext.Sql()
                .Update<ContentVersionCultureVariationDto>(u => u.Set(x => x.UpdateUserId, user.Id)));
            scope.Complete();
        }

        var before = GetContentUserReferences(content.Id);
        Assert.Multiple(() =>
        {
            Assert.That(
                before.Select(x => x.Table).Distinct(),
                Is.EquivalentTo(new[] { NodeDto.TableName, ContentVersionDto.TableName, ContentVersionCultureVariationDto.TableName, LogDto.TableName }));
            Assert.That(before.Select(x => x.UserId), Is.All.EqualTo(user.Id));
        });

        // Act
        userService.Delete(user, true);

        // Assert: the same rows are still there, without the user.
        Assert.That(userService.GetUserById(user.Id), Is.Null);

        var after = GetContentUserReferences(content.Id);
        Assert.Multiple(() =>
        {
            Assert.That(after.Select(x => (x.Table, x.RowId)), Is.EquivalentTo(before.Select(x => (x.Table, x.RowId))));
            Assert.That(after.Select(x => x.UserId), Is.All.Null);
        });

        var saved = contentService.GetById(content.Key);
        Assert.That(saved, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(saved.CreatorId, Is.EqualTo(Constants.Security.UnknownUserId));
            Assert.That(saved.WriterId, Is.EqualTo(Constants.Security.UnknownUserId));
            Assert.That(saved.IsCulturePublished("en-US"), Is.True);
        });
    }

    private List<(string Table, int RowId, int? UserId)> GetContentUserReferences(int contentId)
    {
        using var scope = ScopeProvider.CreateScope(autoComplete: true);
        var database = ScopeAccessor.AmbientScope.Database;

        var nodes = database.Fetch<NodeDto>(database.SqlContext.Sql()
            .Select<NodeDto>()
            .From<NodeDto>()
            .Where<NodeDto>(x => x.NodeId == contentId));
        var versions = database.Fetch<ContentVersionDto>(database.SqlContext.Sql()
            .Select<ContentVersionDto>()
            .From<ContentVersionDto>()
            .Where<ContentVersionDto>(x => x.NodeId == contentId));
        var variations = database.Fetch<ContentVersionCultureVariationDto>(database.SqlContext.Sql()
            .Select<ContentVersionCultureVariationDto>()
            .From<ContentVersionCultureVariationDto>()
            .WhereIn<ContentVersionCultureVariationDto>(x => x.VersionId, versions.Select(x => x.Id).ToArray()));
        var logs = database.Fetch<LogDto>(database.SqlContext.Sql()
            .Select<LogDto>()
            .From<LogDto>()
            .Where<LogDto>(x => x.NodeId == contentId));

        return
        [
            .. nodes.Select(x => (NodeDto.TableName, x.NodeId, x.UserId)),
            .. versions.Select(x => (ContentVersionDto.TableName, x.Id, x.UserId)),
            .. variations.Select(x => (ContentVersionCultureVariationDto.TableName, x.Id, x.UpdateUserId)),
            .. logs.Select(x => (LogDto.TableName, x.Id, x.UserId)),
        ];
    }

    [Test]
    public void Can_Perform_Get_On_UserRepository()
    {
        // Arrange
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);
            var userGroupRepository = CreateUserGroupRepository(provider);

            var user = CreateAndCommitUserWithGroup(repository, userGroupRepository);

            // Act
            var updatedItem = repository.Get(user.Key);

            // TODO: this test cannot work, user has 2 sections but the way it's created,
            // they don't show, so the comparison with updatedItem fails - fix!

            // Assert
            AssertPropertyValues(updatedItem, user);
        }
    }

    [Test]
    public void Get_By_Int_Id_Syncs_Cache_And_Returns_Updated_User_When_Cache_Version_Is_Stale()
    {
        const string NewStamp = "stamp-from-other-server";
        ICoreScopeProvider provider = ScopeProvider;
        var caches = new AppCaches(
            new ObjectCacheAppCache(),
            NoAppCache.Instance,
            new IsolatedCaches(_ => new ObjectCacheAppCache()));
        var versionService = new Mock<IRepositoryCacheVersionService>();
        var syncService = new Mock<ICacheSyncService>();
        var repository = CreateRepository(provider, caches, versionService.Object, syncService.Object);
        var user = UserBuilderInstance.WithoutIdentity().Build();

        // A scope that writes users reads its own cache, which syncing doesn't clear.
        using (provider.CreateCoreScope(autoComplete: true))
        {
            repository.Save(user);
        }

        using (provider.CreateCoreScope(autoComplete: true))
        {
            versionService.Setup(x => x.IsCacheSynced<IUser>()).Returns(true);
            Assert.AreEqual(user.SecurityStamp, repository.Get(user.Id)!.SecurityStamp);

            // Another server changes the stamp in the database.
            ScopeAccessor.AmbientScope.Database.Execute(ScopeAccessor.AmbientScope.SqlContext.Sql()
                .Update<UserDto>(u => u.Set(x => x.SecurityStampToken, NewStamp))
                .Where<UserDto>(x => x.Id == user.Id));

            // Syncing is what clears the stale entry, as processing the cache instructions would.
            versionService.Setup(x => x.IsCacheSynced<IUser>()).Returns(false);
            syncService.Setup(x => x.SyncInternal(It.IsAny<CancellationToken>()))
                .Callback(() => caches.IsolatedCaches.GetOrCreate<IUser>().Clear());

            Assert.AreEqual(NewStamp, repository.Get(user.Id)!.SecurityStamp);
            syncService.Verify(x => x.SyncInternal(It.IsAny<CancellationToken>()), Times.Once);
        }
    }

    [Test]
    public void Get_By_Int_Id_Serves_From_Cache_When_Cache_Version_Is_Current()
    {
        const string NewStamp = "stamp-from-other-server";
        ICoreScopeProvider provider = ScopeProvider;
        using (provider.CreateCoreScope(autoComplete: true))
        {
            var caches = new AppCaches(
                new ObjectCacheAppCache(),
                NoAppCache.Instance,
                new IsolatedCaches(_ => new ObjectCacheAppCache()));
            var versionService = new Mock<IRepositoryCacheVersionService>();
            versionService.Setup(x => x.IsCacheSynced<IUser>()).Returns(true);
            var syncService = new Mock<ICacheSyncService>();
            var repository = CreateRepository(provider, caches, versionService.Object, syncService.Object);

            var user = UserBuilderInstance.WithoutIdentity().Build();
            repository.Save(user);
            var originalStamp = repository.Get(user.Id)!.SecurityStamp;

            ScopeAccessor.AmbientScope.Database.Execute(ScopeAccessor.AmbientScope.SqlContext.Sql()
                .Update<UserDto>(u => u.Set(x => x.SecurityStampToken, NewStamp))
                .Where<UserDto>(x => x.Id == user.Id));

            Assert.AreEqual(originalStamp, repository.Get(user.Id)!.SecurityStamp);
            syncService.Verify(x => x.SyncInternal(It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public void Get_By_Int_Id_Does_Not_Check_Cache_Version_When_Scope_Does_Not_Cache()
    {
        ICoreScopeProvider provider = ScopeProvider;
        using (provider.CreateCoreScope(repositoryCacheMode: RepositoryCacheMode.None, autoComplete: true))
        {
            var caches = new AppCaches(
                new ObjectCacheAppCache(),
                NoAppCache.Instance,
                new IsolatedCaches(_ => new ObjectCacheAppCache()));
            var versionService = new Mock<IRepositoryCacheVersionService>();
            var syncService = new Mock<ICacheSyncService>();
            var repository = CreateRepository(provider, caches, versionService.Object, syncService.Object);

            var user = UserBuilderInstance.WithoutIdentity().Build();
            repository.Save(user);

            Assert.IsNotNull(repository.Get(user.Id));
            versionService.Verify(x => x.IsCacheSynced<IUser>(), Times.Never);
            syncService.Verify(x => x.SyncInternal(It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Test]
    public void Can_Perform_GetByQuery_On_UserRepository()
    {
        // Arrange
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);

            CreateAndCommitMultipleUsers(repository);

            // Act
            var query = ScopeProvider.CreateQuery<IUser>().Where(x => x.Username == "TestUser1");
            var result = repository.Get(query);

            // Assert
            Assert.That(result.Count(), Is.GreaterThanOrEqualTo(1));
        }
    }

    [Test]
    public void Can_Perform_GetAll_By_Param_Ids_On_UserRepository()
    {
        // Arrange
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);

            var users = CreateAndCommitMultipleUsers(repository);

            // Act
            var result = repository.GetMany(users[0].Key, users[1].Key).ToArray();

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Any(), Is.True);
            Assert.That(result.Count(), Is.EqualTo(2));
        }
    }

    [Test]
    public void Can_Perform_GetAll_On_UserRepository()
    {
        // Arrange
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);

            CreateAndCommitMultipleUsers(repository);

            // Act
            var result = repository.GetMany().ToArray();

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Any(), Is.True);
            Assert.That(result.Count(), Is.GreaterThanOrEqualTo(3));
        }
    }

    [Test]
    public void Can_Perform_Exists_On_UserRepository()
    {
        // Arrange
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);

            var users = CreateAndCommitMultipleUsers(repository);

            // Act
            var exists = repository.Exists(users[0].Key);

            // Assert
            Assert.That(exists, Is.True);
        }
    }

    [Test]
    public void Can_Perform_Count_On_UserRepository()
    {
        // Arrange
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);

            var users = CreateAndCommitMultipleUsers(repository);

            // Act
            var query = ScopeProvider.CreateQuery<IUser>()
                .Where(x => x.Username == "TestUser1" || x.Username == "TestUser2");
            var result = repository.Count(query);

            // Assert
            Assert.AreEqual(2, result);
        }
    }

    [Test]
    public void Can_Get_Paged_Results_By_Query_And_Filter_And_Groups()
    {
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);

            var users = CreateAndCommitMultipleUsers(repository);
            var query = provider.CreateQuery<IUser>()
                .Where(x => x.Username == "TestUser1" || x.Username == "TestUser2");

            try
            {
                ScopeAccessor.AmbientScope.Database.AsUmbracoDatabase().EnableSqlTrace = true;
                ScopeAccessor.AmbientScope.Database.AsUmbracoDatabase().EnableSqlCount = true;

                // Act
                var result = repository.GetPagedResultsByQuery(
                    query,
                    0,
                    10,
                    out var totalRecs,
                    user => user.Id,
                    Direction.Ascending,
                    includeUserGroups: null,
                    excludeUserGroups: new[] { DatabaseDataCreator.TranslatorGroupAlias },
                    userState: null,
                    userKinds: null,
                    filter: provider.CreateQuery<IUser>().Where(x => x.Id > -1));

                // Assert
                Assert.AreEqual(2, totalRecs);
            }
            finally
            {
                ScopeAccessor.AmbientScope.Database.AsUmbracoDatabase().EnableSqlTrace = false;
                ScopeAccessor.AmbientScope.Database.AsUmbracoDatabase().EnableSqlCount = false;
            }
        }
    }

    [Test]
    public void Can_Get_Paged_Results_With_Filter_And_Groups()
    {
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);

            var users = CreateAndCommitMultipleUsers(repository);

            try
            {
                ScopeAccessor.AmbientScope.Database.AsUmbracoDatabase().EnableSqlTrace = true;
                ScopeAccessor.AmbientScope.Database.AsUmbracoDatabase().EnableSqlCount = true;

                // Act
                var result = repository.GetPagedResultsByQuery(
                    null,
                    0,
                    10,
                    out var totalRecs,
                    user => user.Id,
                    Direction.Ascending,
                    new[] { Constants.Security.AdminGroupAlias, DatabaseDataCreator.SensitiveDataGroupAlias },
                    new[] { DatabaseDataCreator.TranslatorGroupAlias },
                    userState: null,
                    userKinds: null,
                    filter: provider.CreateQuery<IUser>().Where(x => x.Id == -1));

                // Assert
                Assert.AreEqual(1, totalRecs);
            }
            finally
            {
                ScopeAccessor.AmbientScope.Database.AsUmbracoDatabase().EnableSqlTrace = false;
                ScopeAccessor.AmbientScope.Database.AsUmbracoDatabase().EnableSqlCount = false;
            }
        }
    }

    [Test]
    public void Can_Get_Paged_Results_Filtered_By_User_State()
    {
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);

            // Create users in different states:
            // Active: IsApproved = true, IsLockedOut = false, LastLoginDate != null
            var activeUser = new UserBuilder()
                .WithoutIdentity()
                .WithName("ActiveUser")
                .WithLogin("ActiveUser", "password123")
                .WithEmail("active@test.com")
                .WithIsApproved(true)
                .WithIsLockedOut(false)
                .WithLastLoginDate(DateTime.UtcNow.AddDays(-1))
                .Build();
            repository.Save(activeUser);

            // Disabled: IsApproved = false
            var disabledUser = new UserBuilder()
                .WithoutIdentity()
                .WithName("DisabledUser")
                .WithLogin("DisabledUser", "password123")
                .WithEmail("disabled@test.com")
                .WithIsApproved(false)
                .WithIsLockedOut(false)
                .Build();
            repository.Save(disabledUser);

            // LockedOut: IsLockedOut = true
            var lockedOutUser = new UserBuilder()
                .WithoutIdentity()
                .WithName("LockedOutUser")
                .WithLogin("LockedOutUser", "password123")
                .WithEmail("lockedout@test.com")
                .WithIsApproved(true)
                .WithIsLockedOut(true)
                .WithLastLoginDate(DateTime.UtcNow.AddDays(-1))
                .Build();
            repository.Save(lockedOutUser);

            // Test filtering by Active state - should only return the active user.
            var activeResults = repository.GetPagedResultsByQuery(
                null,
                0,
                10,
                out var activeTotal,
                user => user.Id,
                Direction.Ascending,
                includeUserGroups: null,
                excludeUserGroups: null,
                userState: new[] { UserState.Active },
                userKinds: null).ToArray();

            Assert.AreEqual(1, activeTotal);
            Assert.AreEqual(1, activeResults.Length);
            Assert.AreEqual("ActiveUser", activeResults[0].Name);

            // Test filtering by Disabled state - should only return the disabled user.
            var disabledResults = repository.GetPagedResultsByQuery(
                null,
                0,
                10,
                out var disabledTotal,
                user => user.Id,
                Direction.Ascending,
                includeUserGroups: null,
                excludeUserGroups: null,
                userState: new[] { UserState.Disabled },
                userKinds: null).ToArray();

            Assert.AreEqual(1, disabledTotal);
            Assert.AreEqual(1, disabledResults.Length);
            Assert.AreEqual("DisabledUser", disabledResults[0].Name);

            // Test filtering by LockedOut state - should only return the locked out user.
            var lockedOutResults = repository.GetPagedResultsByQuery(
                null,
                0,
                10,
                out var lockedOutTotal,
                user => user.Id,
                Direction.Ascending,
                includeUserGroups: null,
                excludeUserGroups: null,
                userState: new[] { UserState.LockedOut },
                userKinds: null).ToArray();

            Assert.AreEqual(1, lockedOutTotal);
            Assert.AreEqual(1, lockedOutResults.Length);
            Assert.AreEqual("LockedOutUser", lockedOutResults[0].Name);

            // Test filtering by multiple states (Active OR Disabled).
            var multiStateResults = repository.GetPagedResultsByQuery(
                null,
                0,
                10,
                out var multiStateTotal,
                user => user.Id,
                Direction.Ascending,
                includeUserGroups: null,
                excludeUserGroups: null,
                userState: new[] { UserState.Active, UserState.Disabled },
                userKinds: null).ToArray();

            Assert.AreEqual(2, multiStateTotal);
            Assert.AreEqual(2, multiStateResults.Length);
        }
    }

    [Test]
    public void Can_Get_Paged_Results_Filtered_By_User_Kind()
    {
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);

            var defaultUser = new UserBuilder()
                .WithoutIdentity()
                .WithName("DefaultUser")
                .WithLogin("DefaultUser", "password123")
                .WithEmail("default@test.com")
                .WithIsApproved(true)
                .WithIsLockedOut(false)
                .WithLastLoginDate(DateTime.UtcNow.AddDays(-1))
                .Build();
            defaultUser.Kind = UserKind.Default;
            repository.Save(defaultUser);

            var apiUser = new UserBuilder()
                .WithoutIdentity()
                .WithName("ApiUser")
                .WithLogin("ApiUser", "password123")
                .WithEmail("api@test.com")
                .WithIsApproved(true)
                .WithIsLockedOut(false)
                .WithLastLoginDate(DateTime.UtcNow.AddDays(-1))
                .Build();
            apiUser.Kind = UserKind.Api;
            repository.Save(apiUser);

            // Test filtering by Default kind - should include the default user (and the seeded
            // administrator, who is also a Default kind user) but not the API user.
            var defaultResults = repository.GetPagedResultsByQuery(
                null,
                0,
                10,
                out var defaultTotal,
                user => user.Id,
                Direction.Ascending,
                includeUserGroups: null,
                excludeUserGroups: null,
                userState: null,
                userKinds: new[] { UserKind.Default }).ToArray();

            Assert.AreEqual(2, defaultTotal);
            Assert.IsTrue(defaultResults.Any(x => x.Name == "DefaultUser"));
            Assert.IsFalse(defaultResults.Any(x => x.Name == "ApiUser"));

            // Test filtering by Api kind - should only return the API user.
            var apiResults = repository.GetPagedResultsByQuery(
                null,
                0,
                10,
                out var apiTotal,
                user => user.Id,
                Direction.Ascending,
                includeUserGroups: null,
                excludeUserGroups: null,
                userState: null,
                userKinds: new[] { UserKind.Api }).ToArray();

            Assert.AreEqual(1, apiTotal);
            Assert.AreEqual(1, apiResults.Length);
            Assert.AreEqual("ApiUser", apiResults[0].Name);

            // Test with no kind filter - should return all users regardless of kind.
            var allResults = repository.GetPagedResultsByQuery(
                null,
                0,
                10,
                out var allTotal,
                user => user.Id,
                Direction.Ascending,
                includeUserGroups: null,
                excludeUserGroups: null,
                userState: null,
                userKinds: null).ToArray();

            Assert.AreEqual(3, allTotal);
            Assert.IsTrue(allResults.Any(x => x.Name == "DefaultUser"));
            Assert.IsTrue(allResults.Any(x => x.Name == "ApiUser"));
        }
    }

    [Test]
    public void Can_Invalidate_SecurityStamp_On_Username_Change()
    {
        // Arrange
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);
            var userGroupRepository = CreateUserGroupRepository(provider);

            var user = CreateAndCommitUserWithGroup(repository, userGroupRepository);
            var originalSecurityStamp = user.SecurityStamp;

            // Ensure when user generated a security stamp is present
            Assert.That(user.SecurityStamp, Is.Not.Null);
            Assert.That(user.SecurityStamp, Is.Not.Empty);

            // Update username
            user.Username += "UPDATED";
            repository.Save(user);

            // Get the user
            var updatedUser = repository.Get(user.Key);

            // Ensure the Security Stamp is invalidated & no longer the same
            Assert.AreNotEqual(originalSecurityStamp, updatedUser.SecurityStamp);
        }
    }

    [Test]
    public void Validate_Login_Session()
    {
        // Arrange
        ICoreScopeProvider provider = ScopeProvider;
        var user = UserBuilder.CreateUser();
        using (var scope = provider.CreateCoreScope(autoComplete: true))
        {
            var repository = CreateRepository(provider);
            repository.Save(user);
        }

        using (var scope = provider.CreateCoreScope(autoComplete: true))
        {
            var repository = CreateRepository(provider);
            var sessionId = repository.CreateLoginSession(user.Id, "1.2.3.4");

            // manually update this record to be in the past
            ScopeAccessor.AmbientScope.Database.Execute(ScopeAccessor.AmbientScope.SqlContext.Sql()
                .Update<UserLoginDto>(u => u.Set(x => x.LoggedOut, DateTime.UtcNow.AddDays(-100)))
                .Where<UserLoginDto>(x => x.SessionId == sessionId));

            var isValid = repository.ValidateLoginSession(user.Id, sessionId);
            Assert.IsFalse(isValid);

            // create a new one
            sessionId = repository.CreateLoginSession(user.Id, "1.2.3.4");
            isValid = repository.ValidateLoginSession(user.Id, sessionId);
            Assert.IsTrue(isValid);
        }
    }

    [Test]
    public void Can_Perform_Update_On_UserRepository()
    {
        var ct = ContentTypeBuilder.CreateBasicContentType("test");
        var mt = MediaTypeBuilder.CreateSimpleMediaType("testmedia", "TestMedia");

        // Arrange
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope(autoComplete: true))
        {
            var userRepository = CreateRepository(provider);
            var userGroupRepository = CreateUserGroupRepository(provider);

            ContentTypeRepository.Save(ct);
            MediaTypeRepository.Save(mt);

            var content = ContentBuilder.CreateBasicContent(ct);
            var media = MediaBuilder.CreateSimpleMedia(mt, "asdf", -1);

            DocumentRepository.Save(content);
            MediaRepository.Save(media);

            var user = CreateAndCommitUserWithGroup(userRepository, userGroupRepository);

            // Act
            var resolved = (User)userRepository.Get(user.Key);

            resolved.Name = "New Name";

            // the db column is not used, default permissions are taken from the user type's permissions, this is a getter only
            //// resolved.DefaultPermissions = "ZYX";

            resolved.Language = "fr";
            resolved.IsApproved = false;
            resolved.RawPasswordValue = "new";
            resolved.IsLockedOut = true;
            resolved.StartContentIds = new[] { content.Id };
            resolved.StartMediaIds = new[] { media.Id };
            resolved.Email = "new@new.com";
            resolved.Username = "newName";

            userRepository.Save(resolved);

            var updatedItem = (User)userRepository.Get(user.Key);

            // Assert
            Assert.That(updatedItem.Id, Is.EqualTo(resolved.Id));
            Assert.That(updatedItem.Name, Is.EqualTo(resolved.Name));
            Assert.That(updatedItem.Language, Is.EqualTo(resolved.Language));
            Assert.That(updatedItem.IsApproved, Is.EqualTo(resolved.IsApproved));
            Assert.That(updatedItem.RawPasswordValue, Is.EqualTo(resolved.RawPasswordValue));
            Assert.That(updatedItem.IsLockedOut, Is.EqualTo(resolved.IsLockedOut));
            Assert.IsTrue(updatedItem.StartContentIds.UnsortedSequenceEqual(resolved.StartContentIds));
            Assert.IsTrue(updatedItem.StartMediaIds.UnsortedSequenceEqual(resolved.StartMediaIds));
            Assert.That(updatedItem.Email, Is.EqualTo(resolved.Email));
            Assert.That(updatedItem.Username, Is.EqualTo(resolved.Username));
            Assert.That(updatedItem.AllowedSections.Count(), Is.EqualTo(resolved.AllowedSections.Count()));
            foreach (var allowedSection in resolved.AllowedSections)
            {
                Assert.IsTrue(updatedItem.AllowedSections.Contains(allowedSection));
            }
        }
    }

    [Test]
    public void Can_Persist_Document_Blueprint_Start_Nodes_On_UserRepository()
    {
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);

            var user = UserBuilderInstance
                .WithoutIdentity()
                .WithStartDocumentBlueprintIds([Constants.System.Root])
                .Build();
            repository.Save(user);
            scope.Complete();

            var resolved = repository.Get(user.Key);

            Assert.That(resolved.StartDocumentBlueprintIds, Is.EquivalentTo(new[] { Constants.System.Root }));
        }
    }

    [Test]
    public void Can_Clear_Document_Blueprint_Start_Nodes_On_UserRepository()
    {
        ICoreScopeProvider provider = ScopeProvider;
        using (var scope = provider.CreateCoreScope())
        {
            var repository = CreateRepository(provider);

            var user = UserBuilderInstance
                .WithoutIdentity()
                .WithStartDocumentBlueprintIds([Constants.System.Root])
                .Build();
            repository.Save(user);

            var resolved = repository.Get(user.Key);
            resolved.StartDocumentBlueprintIds = [];
            repository.Save(resolved);
            scope.Complete();

            var updated = repository.Get(user.Key);

            Assert.That(updated.StartDocumentBlueprintIds, Is.Empty, "Taking access away has to persist too.");
        }
    }

    private void AssertPropertyValues(IUser updatedItem, IUser originalUser)
    {
        Assert.That(updatedItem.Id, Is.EqualTo(originalUser.Id));
        Assert.That(updatedItem.Name, Is.EqualTo(originalUser.Name));
        Assert.That(updatedItem.Language, Is.EqualTo(originalUser.Language));
        Assert.That(updatedItem.IsApproved, Is.EqualTo(originalUser.IsApproved));
        Assert.That(updatedItem.RawPasswordValue, Is.EqualTo(originalUser.RawPasswordValue));
        Assert.That(updatedItem.IsLockedOut, Is.EqualTo(originalUser.IsLockedOut));
        Assert.IsTrue(updatedItem.StartContentIds.UnsortedSequenceEqual(originalUser.StartContentIds));
        Assert.IsTrue(updatedItem.StartMediaIds.UnsortedSequenceEqual(originalUser.StartMediaIds));
        Assert.That(updatedItem.Email, Is.EqualTo(originalUser.Email));
        Assert.That(updatedItem.Username, Is.EqualTo(originalUser.Username));
        Assert.That(updatedItem.AllowedSections.Count(), Is.EqualTo(originalUser.AllowedSections.Count()));
        foreach (var allowedSection in originalUser.AllowedSections)
        {
            Assert.IsTrue(updatedItem.AllowedSections.Contains(allowedSection));
        }
    }

    private User CreateAndCommitUserWithGroup(IUserRepository repository, IUserGroupRepository userGroupRepository)
    {
        var user = UserBuilderInstance.WithoutIdentity().Build();
        repository.Save(user);

        var group = UserGroupBuilderInstance.Build();
        userGroupRepository.AddOrUpdateGroupWithUsers(group, new[] { user.Id });

        user.AddGroup(UserGroupBuilderInstance.BuildReadOnly(group));

        return user;
    }

    private IUser[] CreateAndCommitMultipleUsers(IUserRepository repository)
    {
        var user1 = UserBuilderInstance.WithoutIdentity().WithSuffix("1").Build();
        var user2 = UserBuilderInstance.WithoutIdentity().WithSuffix("2").Build();
        var user3 = UserBuilderInstance.WithoutIdentity().WithSuffix("3").Build();
        repository.Save(user1);
        repository.Save(user2);
        repository.Save(user3);
        return new IUser[] { user1, user2, user3 };
    }
}
