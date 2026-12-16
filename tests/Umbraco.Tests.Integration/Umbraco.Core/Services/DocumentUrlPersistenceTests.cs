// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.DistributedLocking;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.DistributedLocking;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade.V_17_10_0;
using Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Scoping;
using IScope = Umbraco.Cms.Infrastructure.Scoping.IScope;
using IScopeProvider = Umbraco.Cms.Infrastructure.Scoping.IScopeProvider;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

/// <summary>
/// URL segment rows are maintained inside the transaction that persists the document. These tests drive content
/// operations through <see cref="IContentService"/> and, after each, assert that the rows are what
/// <see cref="IDocumentUrlService.RebuildAllUrlsAsync"/> would produce from the content.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest, Logger = UmbracoTestOptions.Logger.Mock)]
internal sealed class DocumentUrlPersistenceTests : UmbracoIntegrationTest
{
    private const string EnglishIsoCode = "en-US";
    private const string FrenchIsoCode = "fr-FR";

    private static readonly string[] AllCultures = ["*"];
    private static readonly string[] BothCultures = [EnglishIsoCode, FrenchIsoCode];

    private IDocumentUrlService DocumentUrlService => GetRequiredService<IDocumentUrlService>();

    private IDocumentUrlRepository DocumentUrlRepository => GetRequiredService<IDocumentUrlRepository>();

    private ICoreScopeProvider CoreScopeProvider => GetRequiredService<ICoreScopeProvider>();

    private IContentService ContentService => GetRequiredService<IContentService>();

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private ITemplateService TemplateService => GetRequiredService<ITemplateService>();

    private IKeyValueService KeyValueService => GetRequiredService<IKeyValueService>();

    private LockRecorder Locks => GetRequiredService<LockRecorder>();

    private FailableDocumentUrlRepository FailableRepository => GetRequiredService<FailableDocumentUrlRepository>();

    private MutableServerRoleAccessor ServerRoleAccessor => GetRequiredService<MutableServerRoleAccessor>();

    private ContentRefreshRecorder ContentRefreshes => GetRequiredService<ContentRefreshRecorder>();

    private ContentLoadHook LoadHook => GetRequiredService<ContentLoadHook>();

    private ContentType ContentType { get; set; } = null!;

    private Content RootPage { get; set; } = null!;

    private int TemplateId { get; set; }

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.Services.AddUnique<IServerMessenger, ScopedRepositoryTests.LocalServerMessenger>();
        builder.AddNotificationHandler<ContentTreeChangeNotification, ContentTreeChangeDistributedCacheNotificationHandler>();

        builder.UrlSegmentProviders().Insert<SortOrderUrlSegmentProvider>();
        builder.UrlSegmentProviders().Insert<ParentNameUrlSegmentProvider>();

        builder.Services.AddSingleton<ContentLoadHook>();
        builder.Services.AddUnique<ContentService, ContentService>();
        builder.Services.AddUnique<IContentService>(sp => ContentLoadHookProxy.Create(
            sp.GetRequiredService<ContentService>(),
            sp.GetRequiredService<ContentLoadHook>()));

        builder.Services.AddSingleton<MutableServerRoleAccessor>();
        builder.Services.AddUnique<IServerRoleAccessor>(sp => sp.GetRequiredService<MutableServerRoleAccessor>());

        builder.Services.AddSingleton<ContentRefreshRecorder>();
        builder.AddNotificationHandler<ContentCacheRefresherNotification, ContentRefreshRecordingHandler>();

        builder.Services.AddSingleton<LockRecorder>();
        builder.Services.AddUnique<IDistributedLockingMechanismFactory>(sp => new RecordingLockingMechanismFactory(
            ActivatorUtilities.CreateInstance<DefaultDistributedLockingMechanismFactory>(sp),
            sp.GetRequiredService<LockRecorder>()));

        builder.Services.AddSingleton(sp => new FailableDocumentUrlRepository(ActivatorUtilities.CreateInstance<DocumentUrlRepository>(sp)));
        builder.Services.AddUnique<IDocumentUrlRepository>(sp => sp.GetRequiredService<FailableDocumentUrlRepository>());
    }

    [SetUp]
    public async Task SetUpTestData()
    {
        await DocumentUrlService.InitAsync(false, CancellationToken.None);

        var template = TemplateBuilder.CreateTextPageTemplate("defaultTemplate");
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey, CancellationToken.None);
        TemplateId = template.Id;

        ContentType = CreateContentType("page", ContentVariation.Nothing);
        await ContentTypeService.CreateAsync(ContentType, Constants.Security.SuperUserKey);

        RootPage = ContentBuilder.CreateSimpleContent(ContentType, "Root");
        await ContentService.SaveAsync(RootPage, Constants.Security.SuperUserKey, null, CancellationToken.None);
        Assert.That((await ContentService.PublishAsync(RootPage, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        Locks.Clear();
        FailableRepository.FailWrites = false;
        FailableRepository.FailingDocumentKeys.Clear();
        LoadHook.Clear();
        ServerRoleAccessor.CurrentServerRole = ServerRole.Single;
    }

    [Test]
    public async Task Publish_WritesTheRowsInsideTheContentTransaction()
    {
        Content page = await CreatePageAsync("My Page");

        await using (ICoreScope scope = CoreScopeProvider.CreateCoreScope())
        {
            Assert.That((await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

            Assert.That(
                SegmentsFor(page.Key, isDraft: false),
                Is.EqualTo(new[] { "my-page" }),
                "The published row must be written by the transaction that publishes the document, before it commits.");

            scope.Complete();
        }

        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "my-page" }));
    }

    [Test]
    public async Task Publish_WritesTheRows_WithoutTakingTheDocumentUrlsLock()
    {
        Content page = await CreatePageAsync("My Page");
        Locks.Clear();

        PublishResult result = await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.That(result.Success, Is.True, result.Result.ToString());
        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "my-page" }));
        Assert.That(
            Locks.Obtained.Any(x => x.LockId == Constants.Locks.ContentTree && x.Type == DistributedLockType.WriteLock),
            Is.True,
            "The publish must have taken the content tree write lock, otherwise the recorder saw nothing and this test proves nothing.");
        Assert.That(
            Locks.Obtained.Where(x => x.LockId == Constants.Locks.DocumentUrls),
            Is.Empty,
            "A publish must write its URL segment rows under the content tree lock it already holds, not under the global DocumentUrls lock.");
        await AssertTableMatchesRebuildAsync("after publish");
    }

    [Test]
    public async Task FirstPublish_PersistsThePublishedSegmentFromTheName()
    {
        Content page = await CreatePageAsync("First Name");
        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.Empty, "A document that was never published has no published row.");
        Assert.That(SegmentsFor(page.Key, isDraft: true), Is.EqualTo(new[] { "first-name" }));

        Assert.That((await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "first-name" }));
        Assert.That(SegmentsFor(page.Key, isDraft: true), Is.EqualTo(new[] { "first-name" }));
        await AssertTableMatchesRebuildAsync("after the first publish");
    }

    [Test]
    public async Task DraftRename_UpdatesTheDraftRow_AndRepublishingUpdatesThePublishedRow()
    {
        Content page = await CreatePageAsync("Original");
        Assert.That((await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        IContent draft = (await ContentService.GetByIdAsync(page.Key, CancellationToken.None))!;
        draft.Name = "Renamed";
        await ContentService.SaveAsync(draft, Constants.Security.SuperUserKey, null, CancellationToken.None);

        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "original" }), "A draft edit must not change the published row.");
        Assert.That(SegmentsFor(page.Key, isDraft: true), Is.EqualTo(new[] { "renamed" }));
        await AssertTableMatchesRebuildAsync("after a draft rename");

        Assert.That((await ContentService.PublishAsync(draft, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "renamed" }));
        Assert.That(SegmentsFor(page.Key, isDraft: true), Is.EqualTo(new[] { "renamed" }));
        await AssertTableMatchesRebuildAsync("after republishing");
    }

    [Test]
    public async Task Unpublish_RemovesThePublishedRow_AndKeepsTheDraftRow()
    {
        Content page = await CreatePageAsync("My Page");
        Assert.That((await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        Assert.That((await ContentService.UnpublishAsync(page, "*", Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.Empty);
        Assert.That(SegmentsFor(page.Key, isDraft: true), Is.EqualTo(new[] { "my-page" }));
        await AssertTableMatchesRebuildAsync("after unpublish");

        Assert.That((await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "my-page" }));
        await AssertTableMatchesRebuildAsync("after publishing again");
    }

    [Test]
    public async Task MoveToRecycleBin_RemovesAllRows_AndARestoredDocumentGetsThemBack()
    {
        Content page = await CreatePageAsync("My Page");
        Assert.That((await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        Assert.That((await ContentService.MoveToRecycleBinAsync(page, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        Assert.That(RowsFor(page.Key), Is.Empty, "A trashed document is not routable, so its rows must go.");
        await AssertTableMatchesRebuildAsync("after trash");

        Assert.That((await ContentService.MoveAsync(page, RootPage.Key, includeDescendants: true, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        Assert.That(SegmentsFor(page.Key, isDraft: true), Is.EqualTo(new[] { "my-page" }));
        await AssertTableMatchesRebuildAsync("after restore");

        Assert.That((await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "my-page" }));
        await AssertTableMatchesRebuildAsync("after publishing the restored document");
    }

    [Test]
    public async Task Move_Sort_Rollback_AndCopy_KeepTheRowsConsistent()
    {
        Content otherParent = await CreatePageAsync("Other Parent");
        Assert.That((await ContentService.PublishAsync(otherParent, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        Content page = await CreatePageAsync("My Page");
        Assert.That((await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        Assert.That((await ContentService.MoveAsync(page, otherParent.Key, includeDescendants: true, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        await AssertTableMatchesRebuildAsync("after move");

        Assert.That((await ContentService.SortAsync(new[] { page.Key }, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        await AssertTableMatchesRebuildAsync("after sort");

        IContent draft = (await ContentService.GetByIdAsync(page.Key, CancellationToken.None))!;
        draft.Name = "Draft Name";
        await ContentService.SaveAsync(draft, Constants.Security.SuperUserKey, null, CancellationToken.None);
        var oldestVersionId = (await ContentService.GetVersionIdsAsync(page.Key, 0, int.MaxValue, CancellationToken.None)).Min();
        Assert.That((await ContentService.RollbackAsync(page.Key, oldestVersionId, "*", Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        await AssertTableMatchesRebuildAsync("after rollback");

        IContent copy = (await ContentService.CopyAsync(page, RootPage.Key, relateToOriginal: false, recursive: true, Constants.Security.SuperUserKey, CancellationToken.None)).Result!;
        Assert.That(SegmentsFor(copy.Key, isDraft: false), Is.Empty, "An unpublished copy has no published row.");
        Assert.That(SegmentsFor(copy.Key, isDraft: true), Is.Not.Empty);
        await AssertTableMatchesRebuildAsync("after copy");
    }

    [Test]
    public async Task VariantContent_UnpublishingOneCulture_RemovesOnlyThatCulturesPublishedRow()
    {
        (ILanguage english, ILanguage french, Content page) = await CreatePublishedVariantPageAsync();
        Assert.That(
            RowsFor(page.Key).Where(x => x.IsDraft is false).Select(x => (x.LanguageId, x.UrlSegment)),
            Is.EquivalentTo(new[] { ((int?)english.Id, "english-name"), ((int?)french.Id, "nom-francais") }));
        await AssertTableMatchesRebuildAsync("after publishing both cultures");

        Assert.That((await ContentService.UnpublishAsync(page, FrenchIsoCode, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        Assert.That(
            RowsFor(page.Key).Where(x => x.IsDraft is false).Select(x => (x.LanguageId, x.UrlSegment)),
            Is.EquivalentTo(new[] { ((int?)english.Id, "english-name") }));
        Assert.That(RowsFor(page.Key).Count(x => x.IsDraft), Is.EqualTo(2), "Both cultures keep their draft rows.");
        await AssertTableMatchesRebuildAsync("after unpublishing one culture");

        Assert.That((await ContentService.UnpublishAsync(page, EnglishIsoCode, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        Assert.That(RowsFor(page.Key).Where(x => x.IsDraft is false), Is.Empty, "Unpublishing the last culture unpublishes the document.");
        await AssertTableMatchesRebuildAsync("after unpublishing the last culture");
    }

    [Test]
    public async Task Publish_WithScopedNotificationsSuppressed_StillWritesTheRows()
    {
        Content page = await CreatePageAsync("My Page");

        await using (ICoreScope scope = CoreScopeProvider.CreateCoreScope())
        {
            using (scope.Notifications.Suppress())
            {
                Assert.That((await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
            }

            scope.Complete();
        }

        Assert.That(
            SegmentsFor(page.Key, isDraft: false),
            Is.EqualTo(new[] { "my-page" }),
            "The rows are part of the content transaction, so suppressing the scoped notifications must not lose them.");
    }

    [Test]
    public async Task WriteFailure_RollsBackThePublish()
    {
        Content page = await CreatePageAsync("My Page");
        FailableRepository.FailWrites = true;

        try
        {
            Assert.That(async () => await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None), Throws.Exception);
        }
        finally
        {
            FailableRepository.FailWrites = false;
        }

        IContent reloaded = (await ContentService.GetByIdAsync(page.Key, CancellationToken.None))!;
        Assert.That(reloaded.Published, Is.False, "A publish whose rows cannot be written must roll back, not commit without them.");
        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.Empty);
    }

    [Test]
    public async Task SaveBlueprint_DoesNotWriteRows()
    {
        Content blueprint = ContentBuilder.CreateSimpleContent(ContentType, "Blueprint");

        await ContentService.SaveBlueprintAsync(blueprint, null, Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.That(RowsFor(blueprint.Key), Is.Empty);
    }

    [Test]
    public async Task PublishBranch_WritesRowsForEveryDescendant()
    {
        Content parent = await CreatePageAsync("Parent");
        var children = new List<Content>();
        for (var i = 1; i <= 5; i++)
        {
            children.Add(await CreatePageAsync($"Child {i}", parent.Id));
        }

        await ContentService.PublishBranchAsync(parent, PublishBranchFilter.IncludeUnpublished, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None);

        Assert.That(SegmentsFor(parent.Key, isDraft: false), Is.EqualTo(new[] { "parent" }));
        foreach (Content child in children)
        {
            Assert.That(SegmentsFor(child.Key, isDraft: false), Is.EqualTo(new[] { child.Name!.ToLowerInvariant().Replace(' ', '-') }));
        }

        await AssertTableMatchesRebuildAsync("after publishing a branch");
    }

    [Test]
    public async Task Publish_UpdatesTheInMemoryCache()
    {
        Content page = await CreatePageAsync("My Page");

        Assert.That((await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        Assert.That(DocumentUrlService.GetUrlSegment(page.Key, EnglishIsoCode, isDraft: false), Is.EqualTo("my-page"));
    }

    [Test]
    public async Task CreateOrUpdateUrlSegmentsAsync_TakesTheContentTreeReadLock_BeforeTheDocumentUrlsWriteLock()
    {
        Content page = await CreatePageAsync("My Page");
        Assert.That((await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        // Load the document first: loading it takes the content tree read lock on its own, which would hide whether
        // the write takes it.
        IContent document = (await ContentService.GetByIdAsync(page.Key, CancellationToken.None))!;
        Locks.Clear();

        await DocumentUrlService.CreateOrUpdateUrlSegmentsAsync([document]);

        AssertContentTreeReadLockPrecedesDocumentUrlsWriteLock();
        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "my-page" }));
    }

    [Test]
    public async Task PersistUrlSegmentsAsync_OutsideAContentTransaction_TakesTheContentTreeReadLock_BeforeTheDocumentUrlsWriteLock()
    {
        Content page = await CreatePageAsync("My Page");
        Assert.That((await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        IContent document = (await ContentService.GetByIdAsync(page.Key, CancellationToken.None))!;
        Locks.Clear();

        await DocumentUrlService.PersistUrlSegmentsAsync(document, contentTreeWriteLockHeld: false);

        AssertContentTreeReadLockPrecedesDocumentUrlsWriteLock();
        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "my-page" }));
    }

    [Test]
    public async Task SortChildren_WhenAProviderMayAffectDescendantSegments_RewritesTheRowsOfTheChildren()
    {
        ContentType parentType = CreateContentType(SortOrderUrlSegmentProvider.ParentContentTypeAlias, ContentVariation.Nothing);
        await ContentTypeService.CreateAsync(parentType, Constants.Security.SuperUserKey);
        Content parent = ContentBuilder.CreateSimpleContent(parentType, "Parent", RootPage.Id);
        await ContentService.SaveAsync(parent, Constants.Security.SuperUserKey, null, CancellationToken.None);
        Assert.That((await ContentService.PublishAsync(parent, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        var children = new List<Content>();
        for (var i = 0; i < 3; i++)
        {
            Content child = await CreatePageAsync($"Child {i}", parent.Id);
            Assert.That((await ContentService.PublishAsync(child, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
            children.Add(child);
        }

        Assert.That(SegmentsFor(children[0].Key, isDraft: false), Is.EqualTo(new[] { "position-0" }));

        Assert.That((await ContentService.SortChildrenAsync(parent.Key, children.Select(x => x.Key).Reverse().ToArray(), Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(SegmentsFor(children[0].Key, isDraft: false), Is.EqualTo(new[] { "position-2" }));
            Assert.That(SegmentsFor(children[2].Key, isDraft: false), Is.EqualTo(new[] { "position-0" }));
        });
        await AssertTableMatchesRebuildAsync("after sorting children without saving them");
    }

    [Test]
    public async Task PublishingAParentAgain_WhenAProviderMayAffectDescendantSegments_RewritesTheRowsOfTheDescendants()
    {
        ContentType parentType = CreateContentType(ParentNameUrlSegmentProvider.ParentContentTypeAlias, ContentVariation.Nothing);
        await ContentTypeService.CreateAsync(parentType, Constants.Security.SuperUserKey);
        Content parent = ContentBuilder.CreateSimpleContent(parentType, "Parent", RootPage.Id);
        await ContentService.SaveAsync(parent, Constants.Security.SuperUserKey, null, CancellationToken.None);
        Assert.That((await ContentService.PublishAsync(parent, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        Content child = await CreatePageAsync("Child", parent.Id);
        Assert.That((await ContentService.PublishAsync(child, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        Assert.That(SegmentsFor(child.Key, isDraft: false), Is.EqualTo(new[] { "parent-child" }));

        // Publishing an unpublished parent again refreshes its branch, which saves the parent but not the child.
        Assert.That((await ContentService.UnpublishAsync(parent, "*", Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        parent.Name = "Renamed";
        await ContentService.SaveAsync(parent, Constants.Security.SuperUserKey, null, CancellationToken.None);
        Assert.That((await ContentService.PublishAsync(parent, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        Assert.That(SegmentsFor(child.Key, isDraft: false), Is.EqualTo(new[] { "renamed-child" }));
        await AssertTableMatchesRebuildAsync("after publishing the parent again");
    }

    [Test]
    public async Task CreateOrUpdateUrlSegmentsByKey_NeverReplacesTheRowsOfASaveThatCommitsAfterTheLoad()
    {
        IgnoreOnSqlite();
        Content page = await CreatePageAsync("Original");
        Assert.That((await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        Task competingPublish = LoadHook.RunAfterNextLoad(nameof(IContentService.GetByIdAsync), () => RenameAndPublishAsync(page.Key, "Renamed"));

        await DocumentUrlService.CreateOrUpdateUrlSegmentsAsync(page.Key);
        await competingPublish;

        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "renamed" }));
    }

    [Test]
    public async Task CreateOrUpdateUrlSegmentsWithDescendantsByKey_NeverReplacesTheRowsOfASaveThatCommitsAfterTheLoad()
    {
        IgnoreOnSqlite();
        Content parent = await CreatePageAsync("Parent");
        Assert.That((await ContentService.PublishAsync(parent, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        Content child = await CreatePageAsync("Original", parent.Id);
        Assert.That((await ContentService.PublishAsync(child, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        Task competingPublish = LoadHook.RunAfterNextLoad(nameof(IContentService.GetDescendantsAsync), () => RenameAndPublishAsync(child.Key, "Renamed"));

        await DocumentUrlService.CreateOrUpdateUrlSegmentsWithDescendantsAsync(parent.Key);
        await competingPublish;

        Assert.That(SegmentsFor(child.Key, isDraft: false), Is.EqualTo(new[] { "renamed" }));
    }

    [Test]
    public async Task Repair_WhenRequested_RestoresMissingRows_AndRecordsThatItRan()
    {
        Content invariantPage = await CreatePageAsync("Invariant Page");
        Assert.That((await ContentService.PublishAsync(invariantPage, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        (_, ILanguage french, Content variantPage) = await CreatePublishedVariantPageAsync();
        Content draftOnlyPage = await CreatePageAsync("Draft Only");
        List<(int? LanguageId, bool IsDraft, string UrlSegment)> expectedInvariant = RowsFor(invariantPage.Key);
        List<(int? LanguageId, bool IsDraft, string UrlSegment)> expectedVariant = RowsFor(variantPage.Key);
        List<(int? LanguageId, bool IsDraft, string UrlSegment)> expectedDraftOnly = RowsFor(draftOnlyPage.Key);

        // Lose the invariant page's published row, the French published row of the variant page, and every row of
        // the draft-only page, as a write that never happened would.
        KeepOnly(invariantPage.Key, x => x.IsDraft);
        KeepOnly(variantPage.Key, x => x.IsDraft || x.LanguageId != french.Id);
        KeepOnly(draftOnlyPage.Key, _ => false);
        await KeyValueService.SetValueAsync(RepairMissingDocumentUrlSegmentsNotificationHandler.RepairRequestKey, bool.TrueString);

        await RunRepairAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(RowsFor(invariantPage.Key), Is.EquivalentTo(expectedInvariant));
            Assert.That(RowsFor(variantPage.Key), Is.EquivalentTo(expectedVariant));
            Assert.That(RowsFor(draftOnlyPage.Key), Is.EquivalentTo(expectedDraftOnly));
            Assert.That(await KeyValueService.GetValueAsync(RepairMissingDocumentUrlSegmentsNotificationHandler.RepairRequestKey), Is.EqualTo(bool.FalseString));
            Assert.That(DocumentUrlService.GetUrlSegment(variantPage.Key, FrenchIsoCode, isDraft: false), Is.EqualTo("nom-francais"));
        });
    }

    [Test]
    public async Task Repair_WhenRequested_ReplacesRowsWithoutALanguage_OfAVariantDocument()
    {
        (_, _, Content variantPage) = await CreatePublishedVariantPageAsync();
        List<(int? LanguageId, bool IsDraft, string UrlSegment)> expected = RowsFor(variantPage.Key);

        // Leave only rows without a language, as a variant document has after the rewrite that follows changing its
        // content type from invariant to variant never happened. Each kind of row is still present, so only the
        // language tells that the document's rows are missing.
        await using (ICoreScope scope = CoreScopeProvider.CreateCoreScope())
        {
            DocumentUrlRepository.DeleteByDocumentKey([variantPage.Key]);
            DocumentUrlRepository.Save(
            [
                new PublishedDocumentUrlSegment { DocumentKey = variantPage.Key, LanguageId = null, IsDraft = false, IsPrimary = true, UrlSegment = "invariant-name" },
                new PublishedDocumentUrlSegment { DocumentKey = variantPage.Key, LanguageId = null, IsDraft = true, IsPrimary = true, UrlSegment = "invariant-name" },
            ]);
            scope.Complete();
        }

        Assert.That(DocumentKeysWithMissingUrlSegments(), Is.EqualTo(new[] { variantPage.Key }));

        await KeyValueService.SetValueAsync(RepairMissingDocumentUrlSegmentsNotificationHandler.RepairRequestKey, bool.TrueString);
        await RunRepairAsync();

        Assert.That(RowsFor(variantPage.Key), Is.EquivalentTo(expected));
    }

    [Test]
    public async Task Repair_WhenADocumentFails_RepairsTheOthers_AndRecordsThatItRan()
    {
        Content failingPage = await CreatePageAsync("Failing Page");
        Assert.That((await ContentService.PublishAsync(failingPage, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        Content repairablePage = await CreatePageAsync("Repairable Page");
        Assert.That((await ContentService.PublishAsync(repairablePage, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        List<(int? LanguageId, bool IsDraft, string UrlSegment)> expectedRepairable = RowsFor(repairablePage.Key);
        KeepOnly(failingPage.Key, x => x.IsDraft);
        KeepOnly(repairablePage.Key, x => x.IsDraft);
        await KeyValueService.SetValueAsync(RepairMissingDocumentUrlSegmentsNotificationHandler.RepairRequestKey, bool.TrueString);
        FailableRepository.FailingDocumentKeys.Add(failingPage.Key);

        await RunRepairAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(RowsFor(repairablePage.Key), Is.EquivalentTo(expectedRepairable));
            Assert.That(SegmentsFor(failingPage.Key, isDraft: false), Is.Empty);
            Assert.That(await KeyValueService.GetValueAsync(RepairMissingDocumentUrlSegmentsNotificationHandler.RepairRequestKey), Is.EqualTo(bool.FalseString));
        });
    }

    [Test]
    public async Task Repair_RefreshesTheCacheOfEveryServer_ForTheRepairedDocumentsOnly()
    {
        Content repairedPage = await CreatePageAsync("Repaired Page");
        Assert.That((await ContentService.PublishAsync(repairedPage, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        Content completePage = await CreatePageAsync("Complete Page");
        Assert.That((await ContentService.PublishAsync(completePage, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        KeepOnly(repairedPage.Key, x => x.IsDraft);
        await KeyValueService.SetValueAsync(RepairMissingDocumentUrlSegmentsNotificationHandler.RepairRequestKey, bool.TrueString);
        ContentRefreshes.Clear();

        await RunRepairAsync();

        Assert.That(
            ContentRefreshes.Payloads.Select(x => (x.Key, x.ChangeTypes)),
            Is.EqualTo(new[] { ((Guid?)repairedPage.Key, TreeChangeTypes.RefreshNode) }),
            "Servers that loaded their URL segment cache before the repair must be told to refresh the repaired documents.");
    }

    [Test]
    public async Task Repair_WhenItHasAlreadyRun_LeavesMissingRowsAlone()
    {
        Content page = await CreatePageAsync("My Page");
        Assert.That((await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        KeepOnly(page.Key, x => x.IsDraft);
        await KeyValueService.SetValueAsync(RepairMissingDocumentUrlSegmentsNotificationHandler.RepairRequestKey, bool.FalseString);

        await RunRepairAsync();

        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.Empty, "The repair is a one-off that only runs when requested.");
    }

    [Test]
    public async Task Repair_OnASubscriber_KeepsTheRequestForAnotherServer()
    {
        Content page = await CreatePageAsync("My Page");
        Assert.That((await ContentService.PublishAsync(page, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        KeepOnly(page.Key, x => x.IsDraft);
        await KeyValueService.SetValueAsync(RepairMissingDocumentUrlSegmentsNotificationHandler.RepairRequestKey, bool.TrueString);
        ServerRoleAccessor.CurrentServerRole = ServerRole.Subscriber;

        await RunRepairAsync();

        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.Empty);
        Assert.That(await KeyValueService.GetValueAsync(RepairMissingDocumentUrlSegmentsNotificationHandler.RepairRequestKey), Is.EqualTo(bool.TrueString));
    }

    [Test]
    public async Task MissingUrlSegmentsQuery_SelectsAVariantDocument_WithANamedCultureMissingItsDraftRow()
    {
        (_, ILanguage french, Content variantPage) = await CreatePublishedVariantPageAsync(publishFrench: false);
        Assert.That(DocumentKeysWithMissingUrlSegments(), Is.Empty);

        // The French culture has a name but is not published, so it only has a draft row; the English rows remain.
        KeepOnly(variantPage.Key, x => x.LanguageId != french.Id);

        Assert.That(DocumentKeysWithMissingUrlSegments(), Is.EqualTo(new[] { variantPage.Key }));
    }

    [Test]
    public async Task MissingUrlSegmentsQuery_ReturnsNothing_WhenTheRowsAreComplete()
    {
        Content published = await CreatePageAsync("Published");
        Assert.That((await ContentService.PublishAsync(published, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        await CreatePageAsync("Draft Only");
        await CreatePublishedVariantPageAsync();
        Content trashed = await CreatePageAsync("Trashed");
        Assert.That((await ContentService.PublishAsync(trashed, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        Assert.That((await ContentService.MoveToRecycleBinAsync(trashed, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        Assert.That(DocumentKeysWithMissingUrlSegments(), Is.Empty);
    }

    private async Task RenameAndPublishAsync(Guid key, string name)
    {
        IContent document = (await ContentService.GetByIdAsync(key, CancellationToken.None))!;
        document.Name = name;
        await ContentService.SaveAsync(document, Constants.Security.SuperUserKey, null, CancellationToken.None);
        Assert.That((await ContentService.PublishAsync(document, AllCultures, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
    }

    // The competing save runs on another thread and must wait for the write's content tree read lock, which only SQL
    // Server enforces. The test SQLite database is in memory with a shared cache, where the two transactions block
    // each other on table locks instead.
    private static void IgnoreOnSqlite()
    {
        if (BaseTestDatabase.IsSqlite())
        {
            Assert.Ignore("Needs a database that enforces the content tree read lock across connections.");
        }
    }

    private Task RunRepairAsync()
        => ActivatorUtilities.CreateInstance<RepairMissingDocumentUrlSegmentsNotificationHandler>(Services)
            .HandleAsync(new UmbracoApplicationStartingNotification(RuntimeLevel.Run, false), CancellationToken.None);

    private List<Guid> DocumentKeysWithMissingUrlSegments()
    {
        using IScope scope = GetRequiredService<IScopeProvider>().CreateScope(autoComplete: true);
        return scope.Database.Fetch<Guid>(RepairMissingDocumentUrlSegmentsNotificationHandler.BuildMissingUrlSegmentsQuery(scope.SqlContext));
    }

    private async Task<Content> CreatePageAsync(string name, int? parentId = null)
    {
        Content page = ContentBuilder.CreateSimpleContent(ContentType, name, parentId ?? RootPage.Id);
        await ContentService.SaveAsync(page, Constants.Security.SuperUserKey, null, CancellationToken.None);
        return page;
    }

    private async Task<(ILanguage English, ILanguage French, Content Page)> CreatePublishedVariantPageAsync(bool publishFrench = true)
    {
        ILanguage? french = await LanguageService.GetAsync(FrenchIsoCode);
        if (french is null)
        {
            Assert.That((await LanguageService.CreateAsync(new LanguageBuilder().WithCultureInfo(FrenchIsoCode).Build(), Constants.Security.SuperUserKey)).Success, Is.True);
            french = (await LanguageService.GetAsync(FrenchIsoCode))!;
        }

        ILanguage english = (await LanguageService.GetAsync(EnglishIsoCode))!;

        IContentType? variantType = await ContentTypeService.GetAsync("variantPage");
        if (variantType is null)
        {
            variantType = CreateContentType("variantPage", ContentVariation.Culture);
            Assert.That((await ContentTypeService.CreateAsync(variantType, Constants.Security.SuperUserKey)).Success, Is.True);
        }

        var page = new Content("English Name", RootPage.Id, variantType, -1, EnglishIsoCode);
        page.SetCultureName("Nom Francais", FrenchIsoCode);
        await ContentService.SaveAsync(page, Constants.Security.SuperUserKey, null, CancellationToken.None);
        PublishResult result = await ContentService.PublishAsync(page, publishFrench ? BothCultures : [EnglishIsoCode], Constants.Security.SuperUserKey, CancellationToken.None);
        Assert.That(result.Success, Is.True, result.Result.ToString());

        return (english, french, page);
    }

    private List<(int? LanguageId, bool IsDraft, string UrlSegment)> RowsFor(Guid documentKey)
        => AllRows().Where(x => x.DocumentKey == documentKey).Select(x => (x.LanguageId, x.IsDraft, x.UrlSegment)).ToList();

    private List<string> SegmentsFor(Guid documentKey, bool isDraft)
        => RowsFor(documentKey).Where(x => x.IsDraft == isDraft).Select(x => x.UrlSegment).Distinct().ToList();

    private List<(Guid DocumentKey, int? LanguageId, bool IsDraft, string UrlSegment)> AllRows()
    {
        using (CoreScopeProvider.CreateCoreScope(autoComplete: true))
        {
            return DocumentUrlRepository.GetAll()
                .Select(x => (x.DocumentKey, x.LanguageId, x.IsDraft, x.UrlSegment))
                .ToList();
        }
    }

    /// <summary>
    /// Removes the rows of a document that do not match <paramref name="keep"/>, as if they had never been written.
    /// </summary>
    private void KeepOnly(Guid documentKey, Func<(int? LanguageId, bool IsDraft, string UrlSegment), bool> keep)
    {
        using ICoreScope scope = CoreScopeProvider.CreateCoreScope();
        var kept = DocumentUrlRepository.GetAll()
            .Where(x => x.DocumentKey == documentKey && keep((x.LanguageId, x.IsDraft, x.UrlSegment)))
            .ToList();
        DocumentUrlRepository.DeleteByDocumentKey([documentKey]);
        if (kept.Count > 0)
        {
            DocumentUrlRepository.Save(kept);
        }

        scope.Complete();
    }

    /// <summary>
    /// The rebuild recomputes every document from its persisted state, so per-document writes are correct exactly
    /// when a rebuild changes nothing.
    /// </summary>
    private async Task AssertTableMatchesRebuildAsync(string step)
    {
        List<(Guid DocumentKey, int? LanguageId, bool IsDraft, string UrlSegment)> rows = AllRows();

        await DocumentUrlService.RebuildAllUrlsAsync(CancellationToken.None);

        Assert.That(rows, Is.EquivalentTo(AllRows()), $"The URL segment table must equal what a rebuild would produce {step}.");
    }

    /// <summary>
    /// A write outside a content transaction must take the content tree read lock before the document URL write lock,
    /// the order the rebuild uses, so it cannot overlap a save's in-transaction write for the same document.
    /// </summary>
    private void AssertContentTreeReadLockPrecedesDocumentUrlsWriteLock()
    {
        var obtained = Locks.Obtained.ToList();
        var contentTreeRead = obtained.FindIndex(x => x.LockId == Constants.Locks.ContentTree && x.Type == DistributedLockType.ReadLock);
        var documentUrlsWrite = obtained.FindIndex(x => x.LockId == Constants.Locks.DocumentUrls && x.Type == DistributedLockType.WriteLock);
        Assert.Multiple(() =>
        {
            Assert.That(documentUrlsWrite, Is.GreaterThanOrEqualTo(0), "The write must take the DocumentUrls write lock.");
            Assert.That(contentTreeRead, Is.GreaterThanOrEqualTo(0), "The write must take the ContentTree read lock.");
            Assert.That(contentTreeRead, Is.LessThan(documentUrlsWrite), $"The ContentTree read lock must be acquired before the DocumentUrls write lock; locks in order: {string.Join(", ", obtained)}");
        });
    }

    private ContentType CreateContentType(string alias, ContentVariation variation)
        => (ContentType)new ContentTypeBuilder()
            .WithAlias(alias)
            .WithName(alias)
            .WithContentVariation(variation)
            .AddPropertyGroup()
                .WithAlias("content")
                .WithName("Content")
                .WithSortOrder(1)
                .WithSupportsPublishing(true)
                .AddPropertyType()
                    .WithAlias("title")
                    .WithName("Title")
                    .WithSortOrder(1)
                    .WithVariations(variation)
                    .Done()
                .AddPropertyType()
                    .WithAlias("bodyText")
                    .WithName("Body text")
                    .WithSortOrder(2)
                    .WithVariations(variation)
                    .Done()
                .AddPropertyType()
                    .WithAlias("author")
                    .WithName("Author")
                    .WithSortOrder(3)
                    .WithVariations(variation)
                    .Done()
                .Done()
            .AddAllowedTemplate()
                .WithId(TemplateId)
                .WithAlias("defaultTemplate")
                .WithName("Default Template")
                .Done()
            .WithDefaultTemplateId(TemplateId)
            .Build();

    /// <summary>
    /// Derives the segments of the children of one content type from their sort order, which sorting the children
    /// changes without saving them.
    /// </summary>
    internal sealed class SortOrderUrlSegmentProvider(IContentService contentService) : IUrlSegmentProvider
    {
        public const string ParentContentTypeAlias = "sortedParent";

        public string? GetUrlSegment(IContentBase content, string? culture = null)
            => contentService.GetParentAsync(content as IContent, CancellationToken.None).GetAwaiter().GetResult()?.ContentType.Alias == ParentContentTypeAlias
                ? $"position-{content.SortOrder}"
                : null;

        public bool MayAffectDescendantSegments(IContentBase content) => content.ContentType.Alias == ParentContentTypeAlias;
    }

    /// <summary>
    /// Derives the segments of the children of one content type from the name of their parent.
    /// </summary>
    internal sealed class ParentNameUrlSegmentProvider(IContentService contentService) : IUrlSegmentProvider
    {
        public const string ParentContentTypeAlias = "namingParent";

        public string? GetUrlSegment(IContentBase content, string? culture = null)
        {
            IContent? parent = contentService.GetParentAsync(content as IContent, CancellationToken.None).GetAwaiter().GetResult();
            return parent?.ContentType.Alias == ParentContentTypeAlias
                ? $"{parent.Name!.ToLowerInvariant()}-{content.Name!.ToLowerInvariant()}"
                : null;
        }

        public bool MayAffectDescendantSegments(IContentBase content) => content.ContentType.Alias == ParentContentTypeAlias;
    }

    /// <summary>
    /// Runs an action on another thread straight after the next call to a content service method returns, and gives
    /// it a short time to finish before the caller continues.
    /// </summary>
    internal sealed class ContentLoadHook
    {
        private static readonly TimeSpan _wait = TimeSpan.FromSeconds(2);

        private string? _methodName;
        private Func<Task>? _action;
        private TaskCompletionSource? _completion;

        public Task RunAfterNextLoad(string methodName, Func<Task> action)
        {
            _methodName = methodName;
            _action = action;
            _completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            return _completion.Task;
        }

        public void Clear()
        {
            _methodName = null;
            _action = null;
            _completion = null;
        }

        public void Loaded(string methodName)
        {
            if (methodName != _methodName || _action is null || _completion is null)
            {
                return;
            }

            Func<Task> action = _action;
            TaskCompletionSource completion = _completion;
            Clear();

            // Without the flow of the execution context, the action doesn't join the caller's ambient scope.
            Task run;
            using (ExecutionContext.SuppressFlow())
            {
                run = Task.Run(action);
            }

            run.ContinueWith(
                t =>
                {
                    if (t.Exception is not null)
                    {
                        completion.SetException(t.Exception.InnerExceptions);
                    }
                    else
                    {
                        completion.SetResult();
                    }
                },
                TaskScheduler.Default);
            run.Wait(_wait);
        }
    }

    /// <summary>Delegates to the content service and reports each call to <see cref="ContentLoadHook"/> once it returns.</summary>
    public class ContentLoadHookProxy : DispatchProxy
    {
        private static readonly MethodInfo _reportResultWhenCompleted =
            typeof(ContentLoadHookProxy).GetMethod(nameof(ReportResultWhenCompletedAsync), BindingFlags.Instance | BindingFlags.NonPublic)!;

        private IContentService _inner = null!;
        private ContentLoadHook _hook = null!;

        internal static IContentService Create(IContentService inner, ContentLoadHook hook)
        {
            IContentService proxy = Create<IContentService, ContentLoadHookProxy>();
            var hookProxy = (ContentLoadHookProxy)(object)proxy;
            hookProxy._inner = inner;
            hookProxy._hook = hook;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            object? result;
            try
            {
                result = targetMethod!.Invoke(_inner, args);
            }
            catch (TargetInvocationException ex) when (ex.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
                throw;
            }

            // The content service returns its task before the load has finished, so the call is only reported once
            // that task has completed.
            if (result is Task task)
            {
                return targetMethod.ReturnType.IsGenericType
                    ? _reportResultWhenCompleted
                        .MakeGenericMethod(targetMethod.ReturnType.GetGenericArguments())
                        .Invoke(this, [task, targetMethod.Name])
                    : ReportWhenCompletedAsync(task, targetMethod.Name);
            }

            _hook.Loaded(targetMethod.Name);
            return result;
        }

        private async Task ReportWhenCompletedAsync(Task task, string methodName)
        {
            await task;
            _hook.Loaded(methodName);
        }

        private async Task<TResult> ReportResultWhenCompletedAsync<TResult>(Task<TResult> task, string methodName)
        {
            TResult result = await task;
            _hook.Loaded(methodName);
            return result;
        }
    }

    internal sealed class MutableServerRoleAccessor : IServerRoleAccessor
    {
        public ServerRole CurrentServerRole { get; set; } = ServerRole.Single;
    }

    internal sealed class ContentRefreshRecorder
    {
        private readonly ConcurrentQueue<ContentCacheRefresher.JsonPayload> _payloads = new();

        public IReadOnlyList<ContentCacheRefresher.JsonPayload> Payloads => _payloads.ToList();

        public void Record(IEnumerable<ContentCacheRefresher.JsonPayload> payloads)
        {
            foreach (ContentCacheRefresher.JsonPayload payload in payloads)
            {
                _payloads.Enqueue(payload);
            }
        }

        public void Clear() => _payloads.Clear();
    }

    internal sealed class ContentRefreshRecordingHandler : INotificationHandler<ContentCacheRefresherNotification>
    {
        private readonly ContentRefreshRecorder _recorder;

        public ContentRefreshRecordingHandler(ContentRefreshRecorder recorder) => _recorder = recorder;

        public void Handle(ContentCacheRefresherNotification notification)
        {
            if (notification.MessageObject is IEnumerable<ContentCacheRefresher.JsonPayload> payloads)
            {
                _recorder.Record(payloads);
            }
        }
    }

    internal sealed class LockRecorder
    {
        private readonly ConcurrentQueue<(int LockId, DistributedLockType Type)> _obtained = new();

        public IReadOnlyList<(int LockId, DistributedLockType Type)> Obtained => _obtained.ToList();

        public void Record(int lockId, DistributedLockType type) => _obtained.Enqueue((lockId, type));

        public void Clear() => _obtained.Clear();
    }

    private sealed class RecordingLockingMechanismFactory(IDistributedLockingMechanismFactory inner, LockRecorder recorder)
        : IDistributedLockingMechanismFactory
    {
        private RecordingLockingMechanism? _mechanism;

        public IDistributedLockingMechanism DistributedLockingMechanism
            => _mechanism ??= new RecordingLockingMechanism(inner.DistributedLockingMechanism, recorder);
    }

    private sealed class RecordingLockingMechanism(IDistributedLockingMechanism inner, LockRecorder recorder) : IDistributedLockingMechanism
    {
        public bool Enabled => inner.Enabled;

        public IDistributedLock ReadLock(int lockId, TimeSpan? obtainLockTimeout = null)
        {
            IDistributedLock obtained = inner.ReadLock(lockId, obtainLockTimeout);
            recorder.Record(lockId, DistributedLockType.ReadLock);
            return obtained;
        }

        public IDistributedLock WriteLock(int lockId, TimeSpan? obtainLockTimeout = null)
        {
            IDistributedLock obtained = inner.WriteLock(lockId, obtainLockTimeout);
            recorder.Record(lockId, DistributedLockType.WriteLock);
            return obtained;
        }
    }

    /// <summary>
    /// Delegates to the real repository, and fails every write while <see cref="FailWrites"/> is set, and the writes
    /// for the documents in <see cref="FailingDocumentKeys"/>.
    /// </summary>
    internal sealed class FailableDocumentUrlRepository(IDocumentUrlRepository inner) : IDocumentUrlRepository
    {
        public bool FailWrites { get; set; }

        public HashSet<Guid> FailingDocumentKeys { get; } = [];

        public void Save(IEnumerable<PublishedDocumentUrlSegment> publishedDocumentUrlSegments)
        {
            PublishedDocumentUrlSegment[] segments = publishedDocumentUrlSegments.ToArray();
            ThrowIfFailing(segments.Select(x => x.DocumentKey));
            inner.Save(segments);
        }

        public IEnumerable<PublishedDocumentUrlSegment> GetAll() => inner.GetAll();

        public void DeleteByDocumentKey(IEnumerable<Guid> select)
        {
            Guid[] documentKeys = select.ToArray();
            ThrowIfFailing(documentKeys);
            inner.DeleteByDocumentKey(documentKeys);
        }

        private void ThrowIfFailing(IEnumerable<Guid> documentKeys)
        {
            if (FailWrites || documentKeys.Any(FailingDocumentKeys.Contains))
            {
                throw new InvalidOperationException("Simulated URL segment write failure.");
            }
        }
    }
}
