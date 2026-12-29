// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Reflection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Infrastructure.Persistence.Repositories;

[TestFixture]
internal sealed class RepositoryAmbientScopeTests
{
    [TestCaseSource(nameof(RepositoryCalls))]
    public void Throws_Without_Ambient_Scope(Func<Task> repositoryCall)
        => Assert.ThrowsAsync<InvalidOperationException>(() => repositoryCall());

    [Test]
    public void Content_Type_Cache_Can_Be_Cleared_Without_Ambient_Scope()
        => Assert.DoesNotThrow(() => CreateWithoutScope<ContentTypeCommonRepository>().ClearCache());

    private static IEnumerable<TestCaseData> RepositoryCalls()
    {
        var webhook = new Webhook("https://localhost");
        foreach (TestCaseData testCase in new[]
        {
            Call<IWebhookRepository, WebhookRepository>("GetAllAsync", x => x.GetAllAsync(0, 10)),
            Call<IWebhookRepository, WebhookRepository>("GetAsync", x => x.GetAsync(Guid.NewGuid())),
            Call<IWebhookRepository, WebhookRepository>("GetByIdsAsync", x => x.GetByIdsAsync([Guid.NewGuid()])),
            Call<IWebhookRepository, WebhookRepository>("GetByAliasAsync", x => x.GetByAliasAsync("alias")),
            Call<IWebhookRepository, WebhookRepository>("CreateAsync", x => x.CreateAsync(webhook)),
            Call<IWebhookRepository, WebhookRepository>("UpdateAsync", x => x.UpdateAsync(webhook)),
            Call<IWebhookRepository, WebhookRepository>("DeleteAsync", x => x.DeleteAsync(webhook)),

            Call<IWebhookLogRepository, WebhookLogRepository>("CreateAsync", x => x.CreateAsync(new WebhookLog())),
            Call<IWebhookLogRepository, WebhookLogRepository>("GetPagedAsync", x => x.GetPagedAsync(0, 10)),
            Call<IWebhookLogRepository, WebhookLogRepository>("GetPagedAsync by key", x => x.GetPagedAsync(Guid.NewGuid(), 0, 10)),
            Call<IWebhookLogRepository, WebhookLogRepository>("GetOlderThanDate", x => x.GetOlderThanDate(DateTime.UtcNow)),
            Call<IWebhookLogRepository, WebhookLogRepository>("DeleteByIds", x => x.DeleteByIds([1])),

            Call<IWebhookRequestRepository, WebhookRequestRepository>("CreateAsync", x => x.CreateAsync(new WebhookRequest())),
            Call<IWebhookRequestRepository, WebhookRequestRepository>("DeleteAsync", x => x.DeleteAsync(new WebhookRequest())),
            Call<IWebhookRequestRepository, WebhookRequestRepository>("GetAllAsync", x => x.GetAllAsync()),
            Call<IWebhookRequestRepository, WebhookRequestRepository>("UpdateAsync", x => x.UpdateAsync(new WebhookRequest())),

            Call<INotificationsRepository, NotificationsRepository>("GetUsersNotifications", x => x.GetUsersNotifications([1], "action", [1], Guid.NewGuid())),
            Call<INotificationsRepository, NotificationsRepository>("GetUserNotifications", x => x.GetUserNotifications(Mock.Of<IUser>())),
            Call<INotificationsRepository, NotificationsRepository>("GetEntityNotifications", x => x.GetEntityNotifications(Mock.Of<IEntity>())),
            Call<INotificationsRepository, NotificationsRepository>("SetNotifications", x => x.SetNotifications(Mock.Of<IUser>(), Mock.Of<IEntity>(), ["action"])),
            Call<INotificationsRepository, NotificationsRepository>("DeleteNotifications by entity", x => x.DeleteNotifications(Mock.Of<IEntity>())),
            Call<INotificationsRepository, NotificationsRepository>("DeleteNotifications by user", x => x.DeleteNotifications(Mock.Of<IUser>())),
            Call<INotificationsRepository, NotificationsRepository>("DeleteNotifications by user and entity", x => x.DeleteNotifications(Mock.Of<IUser>(), Mock.Of<IEntity>())),
            Call<INotificationsRepository, NotificationsRepository>("TryCreateNotification", x => x.TryCreateNotification(Mock.Of<IUser>(), Mock.Of<IEntity>(), "action", out _)),

            Call<ITrackedReferencesRepository, TrackedReferencesRepository>("GetPagedRelationsForItem", x => x.GetPagedRelationsForItem(Guid.NewGuid(), 0, 10, false, out _)),
            Call<ITrackedReferencesRepository, TrackedReferencesRepository>("GetPagedRelationsForRecycleBin", x => x.GetPagedRelationsForRecycleBin(Guid.NewGuid(), 0, 10, false, out _)),
            Call<ITrackedReferencesRepository, TrackedReferencesRepository>("GetPagedItemsWithRelations", x => x.GetPagedItemsWithRelations(new HashSet<Guid> { Guid.NewGuid() }, 0, 10, false, out _)),
            Call<ITrackedReferencesRepository, TrackedReferencesRepository>("GetPagedDescendantsInReferences", x => x.GetPagedDescendantsInReferences(Guid.NewGuid(), 0, 10, false, out _)),
            Call<ITrackedReferencesRepository, TrackedReferencesRepository>("GetPagedNodeKeysWithDependantReferencesAsync", x => x.GetPagedNodeKeysWithDependantReferencesAsync(new HashSet<Guid> { Guid.NewGuid() }, Guid.NewGuid(), 0, 10)),

            Call<INavigationRepository, ContentNavigationRepository>("GetContentNodesByObjectType", x => x.GetContentNodesByObjectType(Guid.NewGuid())),
            Call<INavigationRepository, ContentNavigationRepository>("GetTrashedContentNodesByObjectType", x => x.GetTrashedContentNodesByObjectType(Guid.NewGuid())),
            Call<INavigationRepository, ContentNavigationRepository>("GetContentNodeWithAncestors", x => x.GetContentNodeWithAncestors(Guid.NewGuid(), Guid.NewGuid())),

            Call<ICacheInstructionRepository, CacheInstructionRepository>("CountAll", x => x.CountAll()),
            Call<ICacheInstructionRepository, CacheInstructionRepository>("CountPendingInstructions", x => x.CountPendingInstructions(1)),
            Call<ICacheInstructionRepository, CacheInstructionRepository>("GetMaxId", x => x.GetMaxId()),
            Call<ICacheInstructionRepository, CacheInstructionRepository>("Exists", x => x.Exists(1)),
            Call<ICacheInstructionRepository, CacheInstructionRepository>("Add", x => x.Add(new CacheInstruction(0, DateTime.UtcNow, "[]", "origin", 1))),
            Call<ICacheInstructionRepository, CacheInstructionRepository>("GetPendingInstructions", x => x.GetPendingInstructions(1, 10)),
            Call<ICacheInstructionRepository, CacheInstructionRepository>("DeleteInstructionsOlderThan", x => x.DeleteInstructionsOlderThan(DateTime.UtcNow)),

            Call<IIdKeyMapRepository, IdKeyMapRepository>("GetIdForKey by key", x => x.GetIdForKey(Guid.NewGuid(), UmbracoObjectTypes.Document)),
            Call<IIdKeyMapRepository, IdKeyMapRepository>("GetIdForKey by id", x => x.GetIdForKey(1, UmbracoObjectTypes.Document)),

            Call<INodeCountRepository, NodeCountRepository>("GetNodeCount", x => x.GetNodeCount(Guid.NewGuid())),
            Call<INodeCountRepository, NodeCountRepository>("GetMediaCount", x => x.GetMediaCount()),

            Call<IUserDataRepository, UserDataRepository>("GetAsync by key", x => x.GetAsync(Guid.NewGuid())),
            Call<IUserDataRepository, UserDataRepository>("GetAsync paged", x => x.GetAsync(0, 10)),
            Call<IUserDataRepository, UserDataRepository>("Save", x => x.Save(new UserData())),
            Call<IUserDataRepository, UserDataRepository>("Update", x => x.Update(new UserData())),
            Call<IUserDataRepository, UserDataRepository>("Delete", x => x.Delete(new UserData())),

            Call<IContentTypeCommonRepository, ContentTypeCommonRepository>("GetAllTypes", x => x.GetAllTypes()),
        }
        .Concat(ContentVersionCalls<DocumentVersionRepository>())
        .Concat(ContentVersionCalls<ElementVersionRepository>()))
        {
            yield return testCase;
        }
    }

    private static IEnumerable<TestCaseData> ContentVersionCalls<TRepository>()
        where TRepository : IContentVersionRepository
        =>
        [
#pragma warning disable CS0618 // Type or member is obsolete
            Call<IContentVersionRepository, TRepository>("GetContentVersionsEligibleForCleanup", x => x.GetContentVersionsEligibleForCleanup(DateTime.UtcNow, 10)),
#pragma warning restore CS0618 // Type or member is obsolete
            Call<IContentVersionRepository, TRepository>("GetContentVersionsEligibleForCleanup with retention", x => x.GetContentVersionsEligibleForCleanup(DateTime.UtcNow, 7, 10)),
            Call<IContentVersionRepository, TRepository>("GetCleanupPolicies", x => x.GetCleanupPolicies()),
            Call<IContentVersionRepository, TRepository>("GetPagedItemsByContentId", x => x.GetPagedItemsByContentId(1, 0, 10, out _)),
            Call<IContentVersionRepository, TRepository>("DeleteVersions", x => x.DeleteVersions([1])),
            Call<IContentVersionRepository, TRepository>("SetPreventCleanup", x => x.SetPreventCleanup(1, true)),
            Call<IContentVersionRepository, TRepository>("Get", x => x.Get(1)),
        ];

    private static TestCaseData Call<TContract, TRepository>(string name, Func<TContract, object?> call)
        where TRepository : TContract
        => Call<TContract, TRepository>(name, repository => { _ = call(repository); });

    private static TestCaseData Call<TContract, TRepository>(string name, Func<TContract, Task> call)
        where TRepository : TContract
        => CreateTestCase<TRepository>(name, () => call(CreateWithoutScope<TRepository>()));

    private static TestCaseData Call<TContract, TRepository>(string name, Action<TContract> call)
        where TRepository : TContract
        => CreateTestCase<TRepository>(name, () =>
        {
            call(CreateWithoutScope<TRepository>());
            return Task.CompletedTask;
        });

    private static TestCaseData CreateTestCase<TRepository>(string name, Func<Task> call)
        => new TestCaseData(call).SetName($"{nameof(Throws_Without_Ambient_Scope)}({typeof(TRepository).Name}: {name})");

    // Only the dependencies needed to look up the scope are provided, as nothing else may be used without one.
    private static TRepository CreateWithoutScope<TRepository>()
    {
        var scopeAccessor = new Mock<IScopeAccessor>();
        scopeAccessor.Setup(x => x.AmbientScope).Returns((IScope?)null);

        ConstructorInfo constructor = typeof(TRepository).GetConstructors().MaxBy(x => x.GetParameters().Length)!;
        var arguments = constructor.GetParameters()
            .Select(object? (x) => x.ParameterType == typeof(IScopeAccessor) ? scopeAccessor.Object
                : x.ParameterType == typeof(AppCaches) ? AppCaches.Disabled
                : null)
            .ToArray();

        return (TRepository)constructor.Invoke(arguments);
    }
}
