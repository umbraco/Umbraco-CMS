// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.DistributedLocking;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.DistributedLocking;
using Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Scoping;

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

    private ContentType ContentType { get; set; } = null!;

    private Content RootPage { get; set; } = null!;

    private int TemplateId { get; set; }

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.Services.AddUnique<IServerMessenger, ScopedRepositoryTests.LocalServerMessenger>();
        builder.AddNotificationHandler<ContentTreeChangeNotification, ContentTreeChangeDistributedCacheNotificationHandler>();

        builder.Services.AddSingleton<MutableServerRoleAccessor>();
        builder.Services.AddUnique<IServerRoleAccessor>(sp => sp.GetRequiredService<MutableServerRoleAccessor>());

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
        await TemplateService.CreateAsync(template, Constants.Security.SuperUserKey);
        TemplateId = template.Id;

        ContentType = CreateContentType("page", ContentVariation.Nothing);
        await ContentTypeService.CreateAsync(ContentType, Constants.Security.SuperUserKey);

        RootPage = ContentBuilder.CreateSimpleContent(ContentType, "Root");
        ContentService.Save(RootPage, -1);
        Assert.That(ContentService.Publish(RootPage, AllCultures).Success, Is.True);

        Locks.Clear();
        FailableRepository.FailWrites = false;
        ServerRoleAccessor.CurrentServerRole = ServerRole.Single;
    }

    [Test]
    public void Publish_WritesTheRowsInsideTheContentTransaction()
    {
        Content page = CreatePage("My Page");

        using (ICoreScope scope = CoreScopeProvider.CreateCoreScope())
        {
            Assert.That(ContentService.Publish(page, AllCultures).Success, Is.True);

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
        Content page = CreatePage("My Page");
        Locks.Clear();

        PublishResult result = ContentService.Publish(page, AllCultures);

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
        Content page = CreatePage("First Name");
        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.Empty, "A document that was never published has no published row.");
        Assert.That(SegmentsFor(page.Key, isDraft: true), Is.EqualTo(new[] { "first-name" }));

        Assert.That(ContentService.Publish(page, AllCultures).Success, Is.True);

        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "first-name" }));
        Assert.That(SegmentsFor(page.Key, isDraft: true), Is.EqualTo(new[] { "first-name" }));
        await AssertTableMatchesRebuildAsync("after the first publish");
    }

    [Test]
    public async Task DraftRename_UpdatesTheDraftRow_AndRepublishingUpdatesThePublishedRow()
    {
        Content page = CreatePage("Original");
        Assert.That(ContentService.Publish(page, AllCultures).Success, Is.True);

        IContent draft = ContentService.GetById(page.Id)!;
        draft.Name = "Renamed";
        ContentService.Save(draft, -1);

        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "original" }), "A draft edit must not change the published row.");
        Assert.That(SegmentsFor(page.Key, isDraft: true), Is.EqualTo(new[] { "renamed" }));
        await AssertTableMatchesRebuildAsync("after a draft rename");

        Assert.That(ContentService.Publish(draft, AllCultures).Success, Is.True);

        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "renamed" }));
        Assert.That(SegmentsFor(page.Key, isDraft: true), Is.EqualTo(new[] { "renamed" }));
        await AssertTableMatchesRebuildAsync("after republishing");
    }

    [Test]
    public async Task Unpublish_RemovesThePublishedRow_AndKeepsTheDraftRow()
    {
        Content page = CreatePage("My Page");
        Assert.That(ContentService.Publish(page, AllCultures).Success, Is.True);

        Assert.That(ContentService.Unpublish(page).Success, Is.True);

        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.Empty);
        Assert.That(SegmentsFor(page.Key, isDraft: true), Is.EqualTo(new[] { "my-page" }));
        await AssertTableMatchesRebuildAsync("after unpublish");

        Assert.That(ContentService.Publish(page, AllCultures).Success, Is.True);
        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "my-page" }));
        await AssertTableMatchesRebuildAsync("after publishing again");
    }

    [Test]
    public async Task MoveToRecycleBin_RemovesAllRows_AndARestoredDocumentGetsThemBack()
    {
        Content page = CreatePage("My Page");
        Assert.That(ContentService.Publish(page, AllCultures).Success, Is.True);

        Assert.That(ContentService.MoveToRecycleBin(page).Success, Is.True);
        Assert.That(RowsFor(page.Key), Is.Empty, "A trashed document is not routable, so its rows must go.");
        await AssertTableMatchesRebuildAsync("after trash");

        Assert.That(ContentService.Move(page, RootPage.Id).Success, Is.True);
        Assert.That(SegmentsFor(page.Key, isDraft: true), Is.EqualTo(new[] { "my-page" }));
        await AssertTableMatchesRebuildAsync("after restore");

        Assert.That(ContentService.Publish(page, AllCultures).Success, Is.True);
        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "my-page" }));
        await AssertTableMatchesRebuildAsync("after publishing the restored document");
    }

    [Test]
    public async Task Move_Sort_Rollback_AndCopy_KeepTheRowsConsistent()
    {
        Content otherParent = CreatePage("Other Parent");
        Assert.That(ContentService.Publish(otherParent, AllCultures).Success, Is.True);
        Content page = CreatePage("My Page");
        Assert.That(ContentService.Publish(page, AllCultures).Success, Is.True);

        Assert.That(ContentService.Move(page, otherParent.Id).Success, Is.True);
        await AssertTableMatchesRebuildAsync("after move");

        Assert.That(ContentService.Sort(new[] { page }).Success, Is.True);
        await AssertTableMatchesRebuildAsync("after sort");

        IContent draft = ContentService.GetById(page.Id)!;
        draft.Name = "Draft Name";
        ContentService.Save(draft, -1);
        var oldestVersionId = ContentService.GetVersionIds(page.Id, int.MaxValue).Min();
        Assert.That(ContentService.Rollback(page.Id, oldestVersionId).Success, Is.True);
        await AssertTableMatchesRebuildAsync("after rollback");

        IContent copy = ContentService.Copy(page, RootPage.Id, relateToOriginal: false)!;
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

        Assert.That(ContentService.Unpublish(page, FrenchIsoCode).Success, Is.True);

        Assert.That(
            RowsFor(page.Key).Where(x => x.IsDraft is false).Select(x => (x.LanguageId, x.UrlSegment)),
            Is.EquivalentTo(new[] { ((int?)english.Id, "english-name") }));
        Assert.That(RowsFor(page.Key).Count(x => x.IsDraft), Is.EqualTo(2), "Both cultures keep their draft rows.");
        await AssertTableMatchesRebuildAsync("after unpublishing one culture");

        Assert.That(ContentService.Unpublish(page, EnglishIsoCode).Success, Is.True);
        Assert.That(RowsFor(page.Key).Where(x => x.IsDraft is false), Is.Empty, "Unpublishing the last culture unpublishes the document.");
        await AssertTableMatchesRebuildAsync("after unpublishing the last culture");
    }

    [Test]
    public void Publish_WithScopedNotificationsSuppressed_StillWritesTheRows()
    {
        Content page = CreatePage("My Page");

        using (ICoreScope scope = CoreScopeProvider.CreateCoreScope())
        {
            using (scope.Notifications.Suppress())
            {
                Assert.That(ContentService.Publish(page, AllCultures).Success, Is.True);
            }

            scope.Complete();
        }

        Assert.That(
            SegmentsFor(page.Key, isDraft: false),
            Is.EqualTo(new[] { "my-page" }),
            "The rows are part of the content transaction, so suppressing the scoped notifications must not lose them.");
    }

    [Test]
    public void WriteFailure_RollsBackThePublish()
    {
        Content page = CreatePage("My Page");
        FailableRepository.FailWrites = true;

        try
        {
            Assert.That(() => ContentService.Publish(page, AllCultures), Throws.Exception);
        }
        finally
        {
            FailableRepository.FailWrites = false;
        }

        IContent reloaded = ContentService.GetById(page.Id)!;
        Assert.That(reloaded.Published, Is.False, "A publish whose rows cannot be written must roll back, not commit without them.");
        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.Empty);
    }

    [Test]
    public void SaveBlueprint_DoesNotWriteRows()
    {
        Content blueprint = ContentBuilder.CreateSimpleContent(ContentType, "Blueprint");

        ContentService.SaveBlueprint(blueprint, null, -1);

        Assert.That(RowsFor(blueprint.Key), Is.Empty);
    }

    [Test]
    public async Task PublishBranch_WritesRowsForEveryDescendant()
    {
        Content parent = CreatePage("Parent");
        var children = Enumerable.Range(1, 5).Select(i => CreatePage($"Child {i}", parent.Id)).ToList();

        ContentService.PublishBranch(parent, PublishBranchFilter.IncludeUnpublished, AllCultures);

        Assert.That(SegmentsFor(parent.Key, isDraft: false), Is.EqualTo(new[] { "parent" }));
        foreach (Content child in children)
        {
            Assert.That(SegmentsFor(child.Key, isDraft: false), Is.EqualTo(new[] { child.Name!.ToLowerInvariant().Replace(' ', '-') }));
        }

        await AssertTableMatchesRebuildAsync("after publishing a branch");
    }

    [Test]
    public void Publish_UpdatesTheInMemoryCache()
    {
        Content page = CreatePage("My Page");

        Assert.That(ContentService.Publish(page, AllCultures).Success, Is.True);

        Assert.That(DocumentUrlService.GetUrlSegment(page.Key, EnglishIsoCode, isDraft: false), Is.EqualTo("my-page"));
    }

    [Test]
    public async Task CreateOrUpdateUrlSegmentsAsync_TakesTheContentTreeReadLock_BeforeTheDocumentUrlsWriteLock()
    {
        Content page = CreatePage("My Page");
        Assert.That(ContentService.Publish(page, AllCultures).Success, Is.True);

        // Load the document first: loading it takes the content tree read lock on its own, which would hide whether
        // the write takes it.
        IContent document = ContentService.GetById(page.Id)!;
        Locks.Clear();

        await DocumentUrlService.CreateOrUpdateUrlSegmentsAsync([document]);

        AssertContentTreeReadLockPrecedesDocumentUrlsWriteLock();
        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "my-page" }));
    }

    [Test]
    public async Task PersistUrlSegmentsAsync_OutsideAContentTransaction_TakesTheContentTreeReadLock_BeforeTheDocumentUrlsWriteLock()
    {
        Content page = CreatePage("My Page");
        Assert.That(ContentService.Publish(page, AllCultures).Success, Is.True);
        IContent document = ContentService.GetById(page.Id)!;
        Locks.Clear();

        await DocumentUrlService.PersistUrlSegmentsAsync(document);

        AssertContentTreeReadLockPrecedesDocumentUrlsWriteLock();
        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "my-page" }));
    }

    [Test]
    public async Task InitAsync_WhenRepairIsRequested_RestoresMissingRows_AndClearsTheRequest()
    {
        Content invariantPage = CreatePage("Invariant Page");
        Assert.That(ContentService.Publish(invariantPage, AllCultures).Success, Is.True);
        (_, ILanguage french, Content variantPage) = await CreatePublishedVariantPageAsync();
        Content draftOnlyPage = CreatePage("Draft Only");
        List<(int? LanguageId, bool IsDraft, string UrlSegment)> expectedInvariant = RowsFor(invariantPage.Key);
        List<(int? LanguageId, bool IsDraft, string UrlSegment)> expectedVariant = RowsFor(variantPage.Key);
        List<(int? LanguageId, bool IsDraft, string UrlSegment)> expectedDraftOnly = RowsFor(draftOnlyPage.Key);

        // Lose the invariant page's published row, the French published row of the variant page, and every row of
        // the draft-only page, as a write that never happened would.
        KeepOnly(invariantPage.Key, x => x.IsDraft);
        KeepOnly(variantPage.Key, x => x.IsDraft || x.LanguageId != french.Id);
        KeepOnly(draftOnlyPage.Key, _ => false);
        KeyValueService.SetValue(Cms.Core.Services.DocumentUrlService.RepairMissingUrlSegmentsKey, bool.TrueString);

        await DocumentUrlService.InitAsync(false, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(RowsFor(invariantPage.Key), Is.EquivalentTo(expectedInvariant));
            Assert.That(RowsFor(variantPage.Key), Is.EquivalentTo(expectedVariant));
            Assert.That(RowsFor(draftOnlyPage.Key), Is.EquivalentTo(expectedDraftOnly));
            Assert.That(KeyValueService.GetValue(Cms.Core.Services.DocumentUrlService.RepairMissingUrlSegmentsKey), Is.EqualTo(bool.FalseString));
            Assert.That(DocumentUrlService.GetUrlSegment(variantPage.Key, FrenchIsoCode, isDraft: false), Is.EqualTo("nom-francais"));
        });
    }

    [Test]
    public async Task InitAsync_WhenRepairIsRequested_ReplacesRowsWithoutALanguage_OfAVariantDocument()
    {
        (_, _, Content variantPage) = await CreatePublishedVariantPageAsync();
        List<(int? LanguageId, bool IsDraft, string UrlSegment)> expected = RowsFor(variantPage.Key);

        // Leave only rows without a language, as a variant document has after the rewrite that follows changing its
        // content type from invariant to variant never happened. Each kind of row is still present, so only the
        // language tells that the document's rows are missing.
        using (ICoreScope scope = CoreScopeProvider.CreateCoreScope())
        {
            DocumentUrlRepository.DeleteByDocumentKey([variantPage.Key]);
            DocumentUrlRepository.Save(
            [
                new PublishedDocumentUrlSegment { DocumentKey = variantPage.Key, NullableLanguageId = null, IsDraft = false, IsPrimary = true, UrlSegment = "invariant-name" },
                new PublishedDocumentUrlSegment { DocumentKey = variantPage.Key, NullableLanguageId = null, IsDraft = true, IsPrimary = true, UrlSegment = "invariant-name" },
            ]);
            scope.Complete();
        }

        using (CoreScopeProvider.CreateCoreScope(autoComplete: true))
        {
            Assert.That(DocumentUrlRepository.GetDocumentKeysWithMissingUrlSegments(), Is.EqualTo(new[] { variantPage.Key }));
        }

        KeyValueService.SetValue(Cms.Core.Services.DocumentUrlService.RepairMissingUrlSegmentsKey, bool.TrueString);

        await DocumentUrlService.InitAsync(false, CancellationToken.None);

        Assert.That(RowsFor(variantPage.Key), Is.EquivalentTo(expected));
    }

    [Test]
    public async Task InitAsync_WithoutARepairRequest_LeavesMissingRowsAlone()
    {
        Content page = CreatePage("My Page");
        Assert.That(ContentService.Publish(page, AllCultures).Success, Is.True);
        KeepOnly(page.Key, x => x.IsDraft);

        await DocumentUrlService.InitAsync(false, CancellationToken.None);

        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.Empty, "The repair is a one-off that only runs when requested.");
    }

    [Test]
    public async Task InitAsync_OnASubscriber_KeepsTheRepairRequestForAnotherServer()
    {
        Content page = CreatePage("My Page");
        Assert.That(ContentService.Publish(page, AllCultures).Success, Is.True);
        KeepOnly(page.Key, x => x.IsDraft);
        KeyValueService.SetValue(Cms.Core.Services.DocumentUrlService.RepairMissingUrlSegmentsKey, bool.TrueString);
        ServerRoleAccessor.CurrentServerRole = ServerRole.Subscriber;

        await DocumentUrlService.InitAsync(false, CancellationToken.None);

        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.Empty);
        Assert.That(KeyValueService.GetValue(Cms.Core.Services.DocumentUrlService.RepairMissingUrlSegmentsKey), Is.EqualTo(bool.TrueString));
    }

    [Test]
    public async Task InitAsync_WhenAFullRebuildIsDue_RebuildsAndClearsTheRepairRequest()
    {
        Content page = CreatePage("My Page");
        Assert.That(ContentService.Publish(page, AllCultures).Success, Is.True);
        KeepOnly(page.Key, x => x.IsDraft);
        KeyValueService.SetValue(Cms.Core.Services.DocumentUrlService.RepairMissingUrlSegmentsKey, bool.TrueString);
        KeyValueService.SetValue(Cms.Core.Services.DocumentUrlService.RebuildKey, string.Empty);

        await DocumentUrlService.InitAsync(false, CancellationToken.None);

        Assert.That(SegmentsFor(page.Key, isDraft: false), Is.EqualTo(new[] { "my-page" }));
        Assert.That(KeyValueService.GetValue(Cms.Core.Services.DocumentUrlService.RepairMissingUrlSegmentsKey), Is.EqualTo(bool.FalseString));
    }

    [Test]
    public async Task GetDocumentKeysWithMissingUrlSegments_ReturnsNothing_WhenTheRowsAreComplete()
    {
        Content published = CreatePage("Published");
        Assert.That(ContentService.Publish(published, AllCultures).Success, Is.True);
        CreatePage("Draft Only");
        await CreatePublishedVariantPageAsync();
        Content trashed = CreatePage("Trashed");
        Assert.That(ContentService.Publish(trashed, AllCultures).Success, Is.True);
        Assert.That(ContentService.MoveToRecycleBin(trashed).Success, Is.True);

        using (CoreScopeProvider.CreateCoreScope(autoComplete: true))
        {
            Assert.That(DocumentUrlRepository.GetDocumentKeysWithMissingUrlSegments(), Is.Empty);
        }
    }

    private Content CreatePage(string name, int? parentId = null)
    {
        Content page = ContentBuilder.CreateSimpleContent(ContentType, name, parentId ?? RootPage.Id);
        ContentService.Save(page, -1);
        return page;
    }

    private async Task<(ILanguage English, ILanguage French, Content Page)> CreatePublishedVariantPageAsync()
    {
        ILanguage? french = await LanguageService.GetAsync(FrenchIsoCode);
        if (french is null)
        {
            Assert.That((await LanguageService.CreateAsync(new LanguageBuilder().WithCultureInfo(FrenchIsoCode).Build(), Constants.Security.SuperUserKey)).Success, Is.True);
            french = (await LanguageService.GetAsync(FrenchIsoCode))!;
        }

        ILanguage english = (await LanguageService.GetAsync(EnglishIsoCode))!;

        IContentType? variantType = ContentTypeService.Get("variantPage");
        if (variantType is null)
        {
            variantType = CreateContentType("variantPage", ContentVariation.Culture);
            Assert.That((await ContentTypeService.CreateAsync(variantType, Constants.Security.SuperUserKey)).Success, Is.True);
        }

        var page = new Content("English Name", RootPage.Id, variantType, -1, EnglishIsoCode);
        page.SetCultureName("Nom Francais", FrenchIsoCode);
        ContentService.Save(page, -1);
        PublishResult result = ContentService.Publish(page, BothCultures);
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
                .Select(x => (x.DocumentKey, x.NullableLanguageId, x.IsDraft, x.UrlSegment))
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
            .Where(x => x.DocumentKey == documentKey && keep((x.NullableLanguageId, x.IsDraft, x.UrlSegment)))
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

        await DocumentUrlService.RebuildAllUrlsAsync();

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

    internal sealed class MutableServerRoleAccessor : IServerRoleAccessor
    {
        public ServerRole CurrentServerRole { get; set; } = ServerRole.Single;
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

    /// <summary>Delegates to the real repository, and fails every write while <see cref="FailWrites"/> is set.</summary>
    internal sealed class FailableDocumentUrlRepository(IDocumentUrlRepository inner) : IDocumentUrlRepository
    {
        public bool FailWrites { get; set; }

        public void Save(IEnumerable<PublishedDocumentUrlSegment> publishedDocumentUrlSegments)
        {
            ThrowIfFailing();
            inner.Save(publishedDocumentUrlSegments);
        }

        public IEnumerable<PublishedDocumentUrlSegment> GetAll() => inner.GetAll();

        public void DeleteByDocumentKey(IEnumerable<Guid> select)
        {
            ThrowIfFailing();
            inner.DeleteByDocumentKey(select);
        }

        public IEnumerable<Guid> GetDocumentKeysWithMissingUrlSegments() => inner.GetDocumentKeysWithMissingUrlSegments();

        private void ThrowIfFailing()
        {
            if (FailWrites)
            {
                throw new InvalidOperationException("Simulated URL segment write failure.");
            }
        }
    }
}
