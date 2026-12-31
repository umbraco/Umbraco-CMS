using Examine;
using Examine.Lucene;
using Examine.Lucene.Directories;
using Examine.Lucene.Providers;
using Examine.Search;
using Lucene.Net.Analysis.Standard;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.HostedServices;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Examine;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Attributes;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Examine.Lucene.UmbracoExamine;

/// <summary>
///     Verifies that, with Delivery API member authorization disabled, adding Public Access to content removes the
///     content and all of its descendants from the Delivery API content index, regardless of content variance and of
///     whether the protected content itself is indexed.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class DeliveryApiContentIndexPublicAccessTests : ExamineBaseTest
{
    private const string ProtectedParentTypeAlias = "protectedParentType";

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private IContentService ContentService => GetRequiredService<IContentService>();

    private IPublicAccessService PublicAccessService => GetRequiredService<IPublicAccessService>();

    private IDeliveryApiContentIndexValueSetBuilder ValueSetBuilder => GetRequiredService<IDeliveryApiContentIndexValueSetBuilder>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        base.CustomTestSetup(builder);
        builder.Services.Configure<DeliveryApiSettings>(settings => settings.Enabled = true);
    }

    public static void ExcludeProtectedParentType(IUmbracoBuilder builder)
        => builder.Services.Configure<DeliveryApiSettings>(settings => settings.DisallowedContentTypeAliases = new HashSet<string> { ProtectedParentTypeAlias });

    [SetUp]
    public async Task CreateLanguage()
        => await GetRequiredService<ILanguageService>().CreateAsync(new Language("da-DK", "Danish"), Constants.Security.SuperUserKey);

    [TestCase(true, false, TestName = "Protecting_Content_Removes_All_Descendants_From_Index_When_Protected_Content_Varies_And_Descendants_Do_Not")]
    [TestCase(false, true, TestName = "Protecting_Content_Removes_All_Descendants_From_Index_When_Descendants_Vary_And_Protected_Content_Does_Not")]
    [TestCase(false, false, TestName = "Protecting_Content_Removes_All_Descendants_From_Index_When_Nothing_Varies")]
    [TestCase(true, true, TestName = "Protecting_Content_Removes_All_Descendants_From_Index_When_Everything_Varies")]
    public async Task Protecting_Content_Removes_All_Descendants_From_Index(bool parentVaries, bool descendantsVary)
    {
        TestTree tree = await CreateTree(parentVaries, descendantsVary);
        DeliveryApiContentIndex index = CreateIndex(out IDisposable cleanup);
        using (cleanup)
        {
            IndexAll(index, tree);
            Assert.That(IndexedContentIds(index), Is.SupersetOf(new[] { tree.Parent.Id, tree.Child.Id, tree.Grandchild.Id, tree.Sibling.Id }));

            Protect(tree.Parent, tree.Sibling);
            CreateIndexingHandler(index).HandlePublicAccessChanges();

            var indexedIds = IndexedContentIds(index);
            Assert.Multiple(() =>
            {
                Assert.That(indexedIds, Does.Not.Contain(tree.Parent.Id));
                Assert.That(indexedIds, Does.Not.Contain(tree.Child.Id));
                Assert.That(indexedIds, Does.Not.Contain(tree.Grandchild.Id));
                Assert.That(indexedIds, Does.Contain(tree.Sibling.Id));
            });
        }
    }

    [Test]
    [ConfigureBuilder(ActionName = nameof(ExcludeProtectedParentType))]
    public async Task Protecting_Content_Removes_All_Descendants_From_Index_When_Protected_Content_Is_Not_Indexed()
    {
        TestTree tree = await CreateTree(false, false);
        DeliveryApiContentIndex index = CreateIndex(out IDisposable cleanup);
        using (cleanup)
        {
            IndexAll(index, tree);
            var indexedIds = IndexedContentIds(index);
            Assert.That(indexedIds, Does.Not.Contain(tree.Parent.Id));
            Assert.That(indexedIds, Is.SupersetOf(new[] { tree.Child.Id, tree.Grandchild.Id, tree.Sibling.Id }));

            Protect(tree.Parent, tree.Sibling);
            CreateIndexingHandler(index).HandlePublicAccessChanges();

            indexedIds = IndexedContentIds(index);
            Assert.Multiple(() =>
            {
                Assert.That(indexedIds, Does.Not.Contain(tree.Child.Id));
                Assert.That(indexedIds, Does.Not.Contain(tree.Grandchild.Id));
                Assert.That(indexedIds, Does.Contain(tree.Sibling.Id));
            });
        }
    }

    [Test]
    public async Task Public_Access_Change_Removes_Previously_Leaked_Descendants()
    {
        TestTree tree = await CreateTree(true, false);
        DeliveryApiContentIndex index = CreateIndex(out IDisposable cleanup);
        using (cleanup)
        {
            IndexAll(index, tree);

            // Simulate an index left behind by an earlier version: the protected content's own documents are
            // gone, but its descendants are still indexed.
            Protect(tree.Parent, tree.Sibling);
            index.DeleteFromIndex(IndexIdsFor(index, tree.Parent.Id));
            Assert.That(IndexedContentIds(index), Is.SupersetOf(new[] { tree.Child.Id, tree.Grandchild.Id }));

            CreateIndexingHandler(index).HandlePublicAccessChanges();

            var indexedIds = IndexedContentIds(index);
            Assert.Multiple(() =>
            {
                Assert.That(indexedIds, Does.Not.Contain(tree.Child.Id));
                Assert.That(indexedIds, Does.Not.Contain(tree.Grandchild.Id));
                Assert.That(indexedIds, Does.Contain(tree.Sibling.Id));
            });
        }
    }

    private async Task<TestTree> CreateTree(bool parentVaries, bool descendantsVary)
    {
        IContentType parentType = await CreateContentType(ProtectedParentTypeAlias, parentVaries);
        IContentType descendantType = await CreateContentType("descendantType", descendantsVary);

        parentType.AllowedContentTypes = [new ContentTypeSort(descendantType.Key, 0, descendantType.Alias)];
        await ContentTypeService.UpdateAsync(parentType, Constants.Security.SuperUserKey);
        descendantType.AllowedContentTypes = [new ContentTypeSort(descendantType.Key, 0, descendantType.Alias)];
        await ContentTypeService.UpdateAsync(descendantType, Constants.Security.SuperUserKey);

        IContent parent = CreateAndPublish(parentType, "Parent", null);
        IContent child = CreateAndPublish(descendantType, "Child", parent);
        IContent grandchild = CreateAndPublish(descendantType, "Grandchild", child);
        IContent sibling = CreateAndPublish(descendantType, "Sibling", null);

        return new TestTree(parent, child, grandchild, sibling);
    }

    private async Task<IContentType> CreateContentType(string alias, bool varies)
    {
        IContentType contentType = new ContentTypeBuilder()
            .WithAlias(alias)
            .WithContentVariation(varies ? ContentVariation.Culture : ContentVariation.Nothing)
            .Build();
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        return contentType;
    }

    private IContent CreateAndPublish(IContentType contentType, string name, IContent? parent)
    {
        ContentBuilder builder = new ContentBuilder().WithContentType(contentType);
        if (parent is not null)
        {
            builder = builder.WithParent(parent);
        }

        builder = contentType.VariesByCulture()
            ? builder.WithCultureName("en-US", $"{name} en-US").WithCultureName("da-DK", $"{name} da-DK")
            : builder.WithName(name);

        IContent content = builder.Build();
        ContentService.Save(content);
        ContentService.Publish(content, ["*"]);
        return content;
    }

    private void Protect(IContent content, IContent loginAndErrorPage)
    {
        PublicAccessRule[] rules = [new PublicAccessRule { RuleType = Constants.Conventions.PublicAccess.MemberRoleRuleType, RuleValue = "Members" }];
        Attempt<OperationResult?> result = PublicAccessService.Save(new PublicAccessEntry(content, loginAndErrorPage, loginAndErrorPage, rules));
        Assert.IsTrue(result.Success);
    }

    private DeliveryApiContentIndex CreateIndex(out IDisposable cleanup)
    {
        var luceneDirectory = new RandomIdRAMDirectory();
        IOptionsMonitor<LuceneDirectoryIndexOptions> options = IndexInitializer.GetOptions(
            Constants.UmbracoIndexes.DeliveryApiContentIndexName,
            new LuceneDirectoryIndexOptions
            {
                Analyzer = new StandardAnalyzer(LuceneInfo.CurrentVersion),
                DirectoryFactory = new GenericDirectoryFactory(_ => luceneDirectory),
                FieldDefinitions = GetRequiredService<IDeliveryApiContentIndexFieldDefinitionBuilder>().Build(),
            });

        var index = new DeliveryApiContentIndex(
            GetRequiredService<ILoggerFactory>(),
            Constants.UmbracoIndexes.DeliveryApiContentIndexName,
            options,
            HostingEnvironment,
            RunningRuntimeState,
            GetRequiredService<IDeliveryApiCompositeIdHandler>());

        IDisposable synchronous = index.WithThreadingMode(IndexThreadingMode.Synchronous);
        cleanup = new CompositeDisposable(synchronous, index, luceneDirectory);
        return index;
    }

    private void IndexAll(IIndex index, TestTree tree)
        => index.IndexItems(ValueSetBuilder.GetValueSets(tree.Parent, tree.Child, tree.Grandchild, tree.Sibling).ToArray());

    private DeliveryApiIndexingHandler CreateIndexingHandler(IIndex index)
    {
        IIndex? outIndex = index;
        var examineManager = new Mock<IExamineManager>();
        examineManager
            .Setup(x => x.TryGetIndex(Constants.UmbracoIndexes.DeliveryApiContentIndexName, out outIndex))
            .Returns(true);

        return new DeliveryApiIndexingHandler(
            GetRequiredService<ExamineIndexingMainDomHandler>(),
            examineManager.Object,
            GetRequiredService<ICoreScopeProvider>(),
            GetRequiredService<ILogger<DeliveryApiIndexingHandler>>(),
            GetRequiredService<IOptionsMonitor<DeliveryApiSettings>>(),
            ContentService,
            PublicAccessService,
            ValueSetBuilder,
            GetRequiredService<IDeliveryApiContentIndexHelper>(),
            new SynchronousBackgroundTaskQueue(),
            GetRequiredService<IDeliveryApiCompositeIdHandler>());
    }

    private static int[] IndexedContentIds(IIndex index)
        => index.Searcher
            .CreateQuery()
            .All()
            .SelectField(UmbracoExamineFieldNames.DeliveryApiContentIndex.Id)
            .Execute(QueryOptions.SkipTake(0, 1000))
            .Select(result => int.Parse(result.Values[UmbracoExamineFieldNames.DeliveryApiContentIndex.Id]))
            .Distinct()
            .ToArray();

    private static string[] IndexIdsFor(IIndex index, int contentId)
        => index.Searcher
            .CreateQuery()
            .Field(UmbracoExamineFieldNames.DeliveryApiContentIndex.Id, contentId.ToString())
            .SelectField(UmbracoExamineFieldNames.ItemIdFieldName)
            .Execute()
            .Select(result => result.Id)
            .ToArray();

    private sealed record TestTree(IContent Parent, IContent Child, IContent Grandchild, IContent Sibling);

    private sealed class SynchronousBackgroundTaskQueue : IBackgroundTaskQueue
    {
        public void QueueBackgroundWorkItem(Func<CancellationToken, Task> workItem)
            => workItem(CancellationToken.None).GetAwaiter().GetResult();

        public Task<Func<CancellationToken, Task>?> DequeueAsync(CancellationToken cancellationToken)
            => Task.FromResult<Func<CancellationToken, Task>?>(null);
    }

    private sealed class CompositeDisposable(params IDisposable[] disposables) : IDisposable
    {
        public void Dispose()
        {
            foreach (IDisposable disposable in disposables)
            {
                disposable.Dispose();
            }
        }
    }
}
