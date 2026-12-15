using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Integration.Testing.Search;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Search.Core;

/// <summary>
/// Verifies that adding public access to published content protects the content and all of its descendants in the
/// published content index, whatever the variance of the protected content and its descendants, and whether or not the
/// protected content itself is indexed.
/// </summary>
public class ProtectedDescendantsContentTests : ContentTestBase
{
    private const string MemberGroupName = "Protected Descendants Group";

    private Guid _memberGroupKey;

    private IPublicAccessService PublicAccessService => GetRequiredService<IPublicAccessService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        base.CustomTestSetup(builder);
        builder.AddNotificationHandler<ContentIndexingNotification, CancelIndexingNotificationHandler>();
    }

    [SetUp]
    public async Task SetupTest()
    {
        CancelIndexingNotificationHandler.CancelIndexingFor = [];
        IndexerAndSearcher.Reset();

        await GetRequiredService<ILanguageService>().CreateAsync(
            new LanguageBuilder().WithCultureInfo("da-DK").Build(),
            Constants.Security.SuperUserKey);

        var memberGroup = new MemberGroup { Name = MemberGroupName };
        await GetRequiredService<IMemberGroupService>().CreateAsync(memberGroup, CancellationToken.None);
        _memberGroupKey = memberGroup.Key;
    }

    [TestCase(true, false, TestName = "Protecting_Content_Protects_All_Descendants_When_Protected_Content_Varies_And_Descendants_Do_Not")]
    [TestCase(false, true, TestName = "Protecting_Content_Protects_All_Descendants_When_Descendants_Vary_And_Protected_Content_Does_Not")]
    [TestCase(false, false, TestName = "Protecting_Content_Protects_All_Descendants_When_Nothing_Varies")]
    [TestCase(true, true, TestName = "Protecting_Content_Protects_All_Descendants_When_Everything_Varies")]
    public async Task Protecting_Content_Protects_All_Descendants(bool protectedContentVaries, bool descendantsVary)
    {
        await CreateAndPublishStructureAsync(protectedContentVaries, descendantsVary);

        await ProtectChildAsync();

        IReadOnlyList<TestIndexDocument> documents = IndexerAndSearcher.Dump(IndexAliases.PublishedContent);
        Assert.Multiple(() =>
        {
            Assert.That(documents.Select(document => document.Id), Is.EquivalentTo(new[] { RootKey, ChildKey, GrandchildKey, GreatGrandchildKey }));
            Assert.That(documents.Single(document => document.Id == RootKey).Protection, Is.Null);
            VerifyProtected(documents, ChildKey);
            VerifyProtected(documents, GrandchildKey);
            VerifyProtected(documents, GreatGrandchildKey);
        });
    }

    [TestCase(true, false, TestName = "Protecting_Unindexed_Content_Protects_All_Descendants_When_Protected_Content_Varies_And_Descendants_Do_Not")]
    [TestCase(false, true, TestName = "Protecting_Unindexed_Content_Protects_All_Descendants_When_Descendants_Vary_And_Protected_Content_Does_Not")]
    [TestCase(false, false, TestName = "Protecting_Unindexed_Content_Protects_All_Descendants_When_Nothing_Varies")]
    [TestCase(true, true, TestName = "Protecting_Unindexed_Content_Protects_All_Descendants_When_Everything_Varies")]
    public async Task Protecting_Content_Protects_All_Descendants_When_Protected_Content_Is_Not_Indexed(bool protectedContentVaries, bool descendantsVary)
    {
        CancelIndexingNotificationHandler.CancelIndexingFor = [ChildKey];
        await CreateAndPublishStructureAsync(protectedContentVaries, descendantsVary);

        await ProtectChildAsync();

        IReadOnlyList<TestIndexDocument> documents = IndexerAndSearcher.Dump(IndexAliases.PublishedContent);
        Assert.Multiple(() =>
        {
            Assert.That(documents.Select(document => document.Id), Is.EquivalentTo(new[] { RootKey, GrandchildKey, GreatGrandchildKey }));
            Assert.That(documents.Single(document => document.Id == RootKey).Protection, Is.Null);
            VerifyProtected(documents, GrandchildKey);
            VerifyProtected(documents, GreatGrandchildKey);
        });
    }

    private async Task CreateAndPublishStructureAsync(bool protectedContentVaries, bool descendantsVary)
    {
        IContentType invariantType = await CreateContentTypeAsync("protectedDescendantsInvariant", ContentVariation.Nothing);
        IContentType variantType = await CreateContentTypeAsync("protectedDescendantsVariant", ContentVariation.Culture);
        invariantType.AllowedContentTypes = AllowedTypes(invariantType, variantType);
        await ContentTypeService.UpdateAsync(invariantType, Constants.Security.SuperUserKey);
        variantType.AllowedContentTypes = AllowedTypes(invariantType, variantType);
        await ContentTypeService.UpdateAsync(variantType, Constants.Security.SuperUserKey);

        IContentType descendantType = descendantsVary ? variantType : invariantType;

        IContent root = await CreateContentAsync(RootKey, invariantType, "Root", null);
        IContent child = await CreateContentAsync(ChildKey, protectedContentVaries ? variantType : invariantType, "Child", root);
        IContent grandchild = await CreateContentAsync(GrandchildKey, descendantType, "Grandchild", child);
        await CreateContentAsync(GreatGrandchildKey, descendantType, "Great Grandchild", grandchild);

        await ContentService.PublishBranchAsync(Root(), PublishBranchFilter.IncludeUnpublished, ["*"], Constants.Security.SuperUserKey, CancellationToken.None);
    }

    private async Task<IContentType> CreateContentTypeAsync(string alias, ContentVariation variation)
    {
        IContentType contentType = new ContentTypeBuilder()
            .WithAlias(alias)
            .WithContentVariation(variation)
            .AddPropertyType()
                .WithAlias("title")
                .WithVariations(variation)
                .WithDataTypeId(Constants.DataTypes.Textbox)
                .WithPropertyEditorAlias(Constants.PropertyEditors.Aliases.TextBox)
                .Done()
            .Build();
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);
        return contentType;
    }

    private static ContentTypeSort[] AllowedTypes(params IContentType[] contentTypes)
        => contentTypes.Select((contentType, index) => new ContentTypeSort(contentType.Key, index, contentType.Alias)).ToArray();

    private async Task<IContent> CreateContentAsync(Guid key, IContentType contentType, string name, IContent? parent)
    {
        ContentBuilder builder = new ContentBuilder()
            .WithKey(key)
            .WithContentType(contentType);

        builder = contentType.VariesByCulture()
            ? builder.WithCultureName("en-US", $"{name} EN").WithCultureName("da-DK", $"{name} DA")
            : builder.WithName(name);

        if (parent is not null)
        {
            builder = builder.WithParent(parent);
        }

        Content content = builder.Build();
        await ContentService.SaveAsync(content, Constants.Security.SuperUserKey, null, CancellationToken.None);
        return content;
    }

    private async Task ProtectChildAsync()
    {
        IContent child = Child();
        Attempt<OperationResult?> result = await PublicAccessService.SaveAsync(
            new PublicAccessEntry(child, Root(), Root(), [
                new PublicAccessRule
                {
                    RuleType = Constants.Conventions.PublicAccess.MemberRoleRuleType,
                    RuleValue = MemberGroupName,
                },
            ]));
        Assert.That(result.Success, Is.True);
    }

    private void VerifyProtected(IReadOnlyList<TestIndexDocument> documents, Guid key)
    {
        TestIndexDocument document = documents.Single(d => d.Id == key);
        Assert.That(document.Protection?.AccessIds, Is.EquivalentTo(new[] { _memberGroupKey }), $"Document {key} should be protected.");
    }

    private sealed class CancelIndexingNotificationHandler : INotificationHandler<ContentIndexingNotification>
    {
        public static Guid[] CancelIndexingFor { get; set; } = [];

        public void Handle(ContentIndexingNotification notification)
        {
            if (CancelIndexingFor.Contains(notification.Id))
            {
                notification.Cancel = true;
            }
        }
    }
}
