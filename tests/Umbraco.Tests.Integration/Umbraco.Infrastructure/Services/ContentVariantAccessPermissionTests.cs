// Copyright (c) Umbraco.
// See LICENSE for more details.

using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.ContentEditing;
using Umbraco.Cms.Core.Models.ContentPublishing;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Services;

/// <summary>
///     Proves the server-side enforcement of <see cref="IUserGroup.HasAccessToInvariantForVariant"/> and the
///     existing language-access permissions (<see cref="IUserGroup.HasAccessToAllLanguages"/> and
///     <see cref="IUserGroup.AllowedLanguages"/>) on culture-variant content with both a variant and an
///     invariant property.
/// </summary>
/// <remarks>
///     Deliberately out of scope: blocking a user from *publishing* a language they lack access to is enforced
///     only by the Management API authorization layer (ContentPermissionAuthorizer.IsDeniedForCultures), never
///     inside IContentPublishingService.PublishAsync itself, so it cannot be proven by calling the service
///     directly the way the rest of this fixture does.
/// </remarks>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
public class ContentVariantAccessPermissionTests : UmbracoIntegrationTest
{
    private const string EnglishCulture = "en-US";
    private const string DanishCulture = "da-DK";

    private IContentEditingService ContentEditingService => GetRequiredService<IContentEditingService>();

    private IContentPublishingService ContentPublishingService => GetRequiredService<IContentPublishingService>();

    private IContentService ContentService => GetRequiredService<IContentService>();

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    private IUserService UserService => GetRequiredService<IUserService>();

    private IUserGroupService UserGroupService => GetRequiredService<IUserGroupService>();

    [Test]
    public async Task Can_Edit_And_Publish_Both_Cultures_And_Invariant_With_Access_To_All_Languages()
    {
        var contentKey = await SetupBaselineContentAsync();
        var user = await CreateRestrictedUserAsync(
            hasAccessToAllLanguages: true,
            allowedCultures: [],
            hasAccessToInvariantForVariant: true,
            suffix: "AllLang");

        await EditBothCulturesAndInvariantAsync(contentKey, user.Key, "Updated EN value", "Updated DA value", "Updated invariant value");

        var draft = ContentService.GetById(contentKey)!;
        Assert.Multiple(() =>
        {
            Assert.That(draft.GetValue<string>("variantValue", EnglishCulture), Is.EqualTo("Updated EN value"));
            Assert.That(draft.GetValue<string>("variantValue", DanishCulture), Is.EqualTo("Updated DA value"));
            Assert.That(draft.GetValue<string>("invariantValue"), Is.EqualTo("Updated invariant value"));
        });

        var publishResult = await PublishCulturesAsync(contentKey, user.Key, EnglishCulture, DanishCulture);
        Assert.That(publishResult.Success, Is.True);

        var published = ContentService.GetById(contentKey)!;
        Assert.Multiple(() =>
        {
            Assert.That(published.GetValue<string>("variantValue", EnglishCulture, published: true), Is.EqualTo("Updated EN value"));
            Assert.That(published.GetValue<string>("variantValue", DanishCulture, published: true), Is.EqualTo("Updated DA value"));
            Assert.That(published.GetValue<string>("invariantValue", published: true), Is.EqualTo("Updated invariant value"));
        });
    }

    [Test]
    public async Task Can_Edit_And_Publish_Both_Cultures_And_Invariant_With_Explicit_Access_To_Both_Languages()
    {
        var contentKey = await SetupBaselineContentAsync();
        var user = await CreateRestrictedUserAsync(
            hasAccessToAllLanguages: false,
            allowedCultures: [EnglishCulture, DanishCulture],
            hasAccessToInvariantForVariant: true,
            suffix: "BothLang");

        await EditBothCulturesAndInvariantAsync(contentKey, user.Key, "Updated EN value", "Updated DA value", "Updated invariant value");

        var draft = ContentService.GetById(contentKey)!;
        Assert.Multiple(() =>
        {
            Assert.That(draft.GetValue<string>("variantValue", EnglishCulture), Is.EqualTo("Updated EN value"));
            Assert.That(draft.GetValue<string>("variantValue", DanishCulture), Is.EqualTo("Updated DA value"));
            Assert.That(draft.GetValue<string>("invariantValue"), Is.EqualTo("Updated invariant value"));
        });

        var publishResult = await PublishCulturesAsync(contentKey, user.Key, EnglishCulture, DanishCulture);
        Assert.That(publishResult.Success, Is.True);

        var published = ContentService.GetById(contentKey)!;
        Assert.Multiple(() =>
        {
            Assert.That(published.GetValue<string>("variantValue", EnglishCulture, published: true), Is.EqualTo("Updated EN value"));
            Assert.That(published.GetValue<string>("variantValue", DanishCulture, published: true), Is.EqualTo("Updated DA value"));
            Assert.That(published.GetValue<string>("invariantValue", published: true), Is.EqualTo("Updated invariant value"));
        });
    }

    [TestCase(EnglishCulture, DanishCulture)]
    [TestCase(DanishCulture, EnglishCulture)]
    public async Task Can_Edit_And_Publish_Only_The_Language_The_User_Has_Access_To(string allowedCulture, string otherCulture)
    {
        var contentKey = await SetupBaselineContentAsync();
        var user = await CreateRestrictedUserAsync(
            hasAccessToAllLanguages: false,
            allowedCultures: [allowedCulture],
            hasAccessToInvariantForVariant: true,
            suffix: $"Single-{allowedCulture}");

        var updateResult = await ContentEditingService.UpdateAsync(
            contentKey,
            new ContentUpdateModel
            {
                Properties =
                [
                    new PropertyValueModel { Alias = "variantValue", Value = "Updated allowed value", Culture = allowedCulture },
                    new PropertyValueModel { Alias = "variantValue", Value = "Attempted other value", Culture = otherCulture },
                    new PropertyValueModel { Alias = "invariantValue", Value = "Updated invariant value" },
                ],
            },
            user.Key);
        Assert.That(updateResult.Success, Is.True);

        var draft = ContentService.GetById(contentKey)!;
        Assert.Multiple(() =>
        {
            Assert.That(draft.GetValue<string>("variantValue", allowedCulture), Is.EqualTo("Updated allowed value"));
            Assert.That(draft.GetValue<string>("variantValue", otherCulture), Is.EqualTo(InitialValueFor(otherCulture)));
            Assert.That(draft.GetValue<string>("invariantValue"), Is.EqualTo("Updated invariant value"));
        });

        var publishResult = await PublishCulturesAsync(contentKey, user.Key, allowedCulture);
        Assert.That(publishResult.Success, Is.True);

        var published = ContentService.GetById(contentKey)!;
        Assert.Multiple(() =>
        {
            Assert.That(published.GetValue<string>("variantValue", allowedCulture, published: true), Is.EqualTo("Updated allowed value"));
            Assert.That(published.GetValue<string>("invariantValue", published: true), Is.EqualTo("Updated invariant value"));
        });
    }

    [Test]
    public async Task Cannot_Edit_A_Language_The_User_Does_Not_Have_Access_To()
    {
        var contentKey = await SetupBaselineContentAsync();
        var user = await CreateRestrictedUserAsync(
            hasAccessToAllLanguages: false,
            allowedCultures: [EnglishCulture],
            hasAccessToInvariantForVariant: true,
            suffix: "EnOnlyEdit");

        var updateResult = await ContentEditingService.UpdateAsync(
            contentKey,
            new ContentUpdateModel
            {
                Properties =
                [
                    new PropertyValueModel { Alias = "variantValue", Value = "Initial EN value", Culture = EnglishCulture },
                    new PropertyValueModel { Alias = "variantValue", Value = "Attempted DA value", Culture = DanishCulture },
                    new PropertyValueModel { Alias = "invariantValue", Value = "Initial invariant value" },
                ],
            },
            user.Key);

        // the operation reports success - the disallowed edit is silently discarded, not rejected
        Assert.That(updateResult.Success, Is.True);

        var draft = ContentService.GetById(contentKey)!;
        Assert.That(draft.GetValue<string>("variantValue", DanishCulture), Is.EqualTo(InitialValueFor(DanishCulture)));
    }

    [Test]
    public async Task Cannot_Edit_Invariant_Property_Without_Invariant_Access()
    {
        var contentKey = await SetupBaselineContentAsync();
        var user = await CreateRestrictedUserAsync(
            hasAccessToAllLanguages: true,
            allowedCultures: [],
            hasAccessToInvariantForVariant: false,
            suffix: "NoInvariantEdit");

        await EditBothCulturesAndInvariantAsync(contentKey, user.Key, "Updated EN value", "Updated DA value", "Attempted invariant value");

        var draft = ContentService.GetById(contentKey)!;
        Assert.Multiple(() =>
        {
            // language access is unaffected - both cultures update normally
            Assert.That(draft.GetValue<string>("variantValue", EnglishCulture), Is.EqualTo("Updated EN value"));
            Assert.That(draft.GetValue<string>("variantValue", DanishCulture), Is.EqualTo("Updated DA value"));

            // the invariant edit is silently discarded
            Assert.That(draft.GetValue<string>("invariantValue"), Is.EqualTo("Initial invariant value"));
        });
    }

    [Test]
    public async Task Can_Edit_Invariant_Property_With_Invariant_Access_But_No_Language_Access()
    {
        var contentKey = await SetupBaselineContentAsync();
        var user = await CreateRestrictedUserAsync(
            hasAccessToAllLanguages: false,
            allowedCultures: [],
            hasAccessToInvariantForVariant: true,
            suffix: "InvariantOnlyEdit");

        await EditBothCulturesAndInvariantAsync(contentKey, user.Key, "Attempted EN value", "Attempted DA value", "Updated invariant value");

        var draft = ContentService.GetById(contentKey)!;
        Assert.Multiple(() =>
        {
            // the culture edits are silently discarded
            Assert.That(draft.GetValue<string>("variantValue", EnglishCulture), Is.EqualTo(InitialValueFor(EnglishCulture)));
            Assert.That(draft.GetValue<string>("variantValue", DanishCulture), Is.EqualTo(InitialValueFor(DanishCulture)));

            Assert.That(draft.GetValue<string>("invariantValue"), Is.EqualTo("Updated invariant value"));
        });
    }

    [Test]
    public async Task Cannot_Publish_Pending_Invariant_Change_Without_Invariant_Access()
    {
        var contentKey = await SetupBaselineContentAsync();

        // an authorized user makes a pending (unpublished) invariant edit
        var pendingEditResult = await ContentEditingService.UpdateAsync(
            contentKey,
            new ContentUpdateModel
            {
                Properties =
                [
                    new PropertyValueModel { Alias = "variantValue", Value = "Initial EN value", Culture = EnglishCulture },
                    new PropertyValueModel { Alias = "variantValue", Value = "Initial DA value", Culture = DanishCulture },
                    new PropertyValueModel { Alias = "invariantValue", Value = "Pending invariant value" },
                ],
            },
            Constants.Security.SuperUserKey);
        Assert.That(pendingEditResult.Success, Is.True);

        var restrictedUser = await CreateRestrictedUserAsync(
            hasAccessToAllLanguages: true,
            allowedCultures: [],
            hasAccessToInvariantForVariant: false,
            suffix: "NoInvariantPublish");

        var publishResult = await PublishCulturesAsync(contentKey, restrictedUser.Key, EnglishCulture);

        // publishing the culture succeeds - it's only the pending invariant change that is not promoted
        Assert.That(publishResult.Success, Is.True);

        var content = ContentService.GetById(contentKey)!;
        Assert.Multiple(() =>
        {
            Assert.That(content.GetValue<string>("invariantValue", published: true), Is.EqualTo("Initial invariant value"));
            Assert.That(content.GetValue<string>("invariantValue", published: false), Is.EqualTo("Pending invariant value"));
        });

        // an authorized user can still land the pending change afterwards - it was preserved, not lost
        var followUpPublishResult = await PublishCulturesAsync(contentKey, Constants.Security.SuperUserKey, EnglishCulture);
        Assert.That(followUpPublishResult.Success, Is.True);

        content = ContentService.GetById(contentKey)!;
        Assert.That(content.GetValue<string>("invariantValue", published: true), Is.EqualTo("Pending invariant value"));
    }

    [Test]
    public async Task HasAccessToInvariantForVariant_Is_Not_Consulted_For_Invariant_Content_Type()
    {
        var contentType = ContentTypeBuilder.CreateSimpleContentType("invariantOnly", "Invariant Only");
        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        var createResult = await ContentEditingService.CreateAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                ParentKey = Constants.System.RootKey,
                Variants = [new VariantModel { Name = "Invariant Content" }],
                Properties = [new PropertyValueModel { Alias = "title", Value = "Initial title" }],
            },
            Constants.Security.SuperUserKey);
        Assert.That(createResult.Success, Is.True);
        var contentKey = createResult.Result.Content!.Key;

        var user = await CreateRestrictedUserAsync(
            hasAccessToAllLanguages: true,
            allowedCultures: [],
            hasAccessToInvariantForVariant: false,
            suffix: "InvariantOnlyEdit");

        var updateResult = await ContentEditingService.UpdateAsync(
            contentKey,
            new ContentUpdateModel
            {
                Variants = [new VariantModel { Name = "Updated Invariant Content" }],
                Properties = [new PropertyValueModel { Alias = "title", Value = "Updated title" }],
            },
            user.Key);
        Assert.That(updateResult.Success, Is.True);

        var content = ContentService.GetById(contentKey)!;
        Assert.That(content.GetValue<string>("title"), Is.EqualTo("Updated title"));
        Assert.That(content.Name, Is.EqualTo("Updated Invariant Content"));

        var publishResult = await PublishCulturesAsync(contentKey, user.Key, ["*"]);
        Assert.That(publishResult.Success, Is.True);

        content = ContentService.GetById(contentKey)!;
        Assert.That(content.GetValue<string>("title", published: true), Is.EqualTo("Updated title"));
        Assert.That(content.PublishName, Is.EqualTo("Updated Invariant Content"));
    }

    private static string InitialValueFor(string culture) => culture == EnglishCulture ? "Initial EN value" : "Initial DA value";

    [Test]
    public async Task Scheduled_Publish_Excludes_Pending_Invariant_Change_When_Scheduled_Without_Invariant_Access()
    {
        var contentKey = await SetupBaselineContentAsync();
        await MakePendingInvariantEditAsync(contentKey);
        var restrictedUser = await CreateRestrictedUserAsync(
            hasAccessToAllLanguages: true,
            allowedCultures: [],
            hasAccessToInvariantForVariant: false,
            suffix: "NoInvariantSchedule");

        await SchedulePublishAsync(contentKey, restrictedUser.Key, EnglishCulture);
        ReleaseScheduledContent();

        var content = ContentService.GetById(contentKey)!;
        Assert.Multiple(() =>
        {
            Assert.That(content.GetValue<string>("invariantValue", published: true), Is.EqualTo("Initial invariant value"));
            Assert.That(content.GetValue<string>("invariantValue", published: false), Is.EqualTo("Pending invariant value"));
        });
    }

    [Test]
    public async Task Scheduled_Publish_Includes_Pending_Invariant_Change_When_Scheduled_With_Invariant_Access()
    {
        var contentKey = await SetupBaselineContentAsync();
        await MakePendingInvariantEditAsync(contentKey);
        var user = await CreateRestrictedUserAsync(
            hasAccessToAllLanguages: true,
            allowedCultures: [],
            hasAccessToInvariantForVariant: true,
            suffix: "InvariantSchedule");

        await SchedulePublishAsync(contentKey, user.Key, EnglishCulture);
        ReleaseScheduledContent();

        var content = ContentService.GetById(contentKey)!;
        Assert.That(content.GetValue<string>("invariantValue", published: true), Is.EqualTo("Pending invariant value"));
    }

    [Test]
    public async Task Scheduled_Publish_Includes_Pending_Invariant_Change_When_Any_Released_Culture_Was_Scheduled_With_Invariant_Access()
    {
        var contentKey = await SetupBaselineContentAsync();
        await MakePendingInvariantEditAsync(contentKey);
        var restrictedUser = await CreateRestrictedUserAsync(
            hasAccessToAllLanguages: true,
            allowedCultures: [],
            hasAccessToInvariantForVariant: false,
            suffix: "NoInvariantScheduleMixed");
        var user = await CreateRestrictedUserAsync(
            hasAccessToAllLanguages: true,
            allowedCultures: [],
            hasAccessToInvariantForVariant: true,
            suffix: "InvariantScheduleMixed");

        await SchedulePublishAsync(contentKey, restrictedUser.Key, DanishCulture);
        await SchedulePublishAsync(contentKey, user.Key, EnglishCulture);
        ReleaseScheduledContent();

        var content = ContentService.GetById(contentKey)!;
        Assert.That(content.GetValue<string>("invariantValue", published: true), Is.EqualTo("Pending invariant value"));
    }

    [Test]
    public async Task Scheduled_Publish_Includes_Pending_Invariant_Change_When_Scheduled_Without_A_User()
    {
        var contentKey = await SetupBaselineContentAsync();
        await MakePendingInvariantEditAsync(contentKey);

        var content = ContentService.GetById(contentKey)!;
        ContentService.PersistContentSchedule(
            content,
            ContentScheduleCollection.CreateWithEntry(EnglishCulture, DateTime.UtcNow.AddDays(1), null));
        ReleaseScheduledContent();

        content = ContentService.GetById(contentKey)!;
        Assert.That(content.GetValue<string>("invariantValue", published: true), Is.EqualTo("Pending invariant value"));
    }

    private async Task MakePendingInvariantEditAsync(Guid contentKey)
    {
        var updateResult = await ContentEditingService.UpdateAsync(
            contentKey,
            new ContentUpdateModel
            {
                Properties =
                [
                    new PropertyValueModel { Alias = "variantValue", Value = "Initial EN value", Culture = EnglishCulture },
                    new PropertyValueModel { Alias = "variantValue", Value = "Initial DA value", Culture = DanishCulture },
                    new PropertyValueModel { Alias = "invariantValue", Value = "Pending invariant value" },
                ],
            },
            Constants.Security.SuperUserKey);
        Assert.That(updateResult.Success, Is.True);
    }

    private async Task SchedulePublishAsync(Guid contentKey, Guid userKey, string culture)
    {
        var scheduleResult = await ContentPublishingService.PublishAsync(
            contentKey,
            [new CulturePublishScheduleModel { Culture = culture, Schedule = new ContentScheduleModel { PublishDate = DateTimeOffset.UtcNow.AddDays(1) } }],
            userKey);
        Assert.That(scheduleResult.Success, Is.True, $"Could not schedule publishing: {scheduleResult.Status}");
    }

    private void ReleaseScheduledContent()
    {
        var results = ContentService.PerformScheduledPublish(DateTime.UtcNow.AddDays(2)).ToArray();
        Assert.That(results, Is.Not.Empty);
        Assert.That(results.All(result => result.Success), Is.True, string.Join(", ", results.Select(result => result.Result)));
    }

    private async Task EditBothCulturesAndInvariantAsync(Guid contentKey, Guid userKey, string englishValue, string danishValue, string invariantValue)
    {
        var updateResult = await ContentEditingService.UpdateAsync(
            contentKey,
            new ContentUpdateModel
            {
                Properties =
                [
                    new PropertyValueModel { Alias = "variantValue", Value = englishValue, Culture = EnglishCulture },
                    new PropertyValueModel { Alias = "variantValue", Value = danishValue, Culture = DanishCulture },
                    new PropertyValueModel { Alias = "invariantValue", Value = invariantValue },
                ],
            },
            userKey);
        Assert.That(updateResult.Success, Is.True);
    }

    private async Task<Attempt<ContentPublishingResult, ContentPublishingOperationStatus>> PublishCulturesAsync(Guid contentKey, Guid userKey, params string[] cultures)
        => await ContentPublishingService.PublishAsync(
            contentKey,
            cultures.Select(culture => new CulturePublishScheduleModel { Culture = culture }).ToList(),
            userKey);

    private async Task<Guid> SetupBaselineContentAsync()
    {
        var contentType = await SetupContentTypeAsync();

        var createResult = await ContentEditingService.CreateAsync(
            new ContentCreateModel
            {
                ContentTypeKey = contentType.Key,
                ParentKey = Constants.System.RootKey,
                Variants =
                [
                    new VariantModel { Culture = EnglishCulture, Name = "Initial English Name" },
                    new VariantModel { Culture = DanishCulture, Name = "Initial Danish Name" },
                ],
                Properties =
                [
                    new PropertyValueModel { Alias = "variantValue", Value = InitialValueFor(EnglishCulture), Culture = EnglishCulture },
                    new PropertyValueModel { Alias = "variantValue", Value = InitialValueFor(DanishCulture), Culture = DanishCulture },
                    new PropertyValueModel { Alias = "invariantValue", Value = "Initial invariant value" },
                ],
            },
            Constants.Security.SuperUserKey);
        Assert.That(createResult.Success, Is.True);
        var contentKey = createResult.Result.Content!.Key;

        var publishResult = await PublishCulturesAsync(contentKey, Constants.Security.SuperUserKey, EnglishCulture, DanishCulture);
        Assert.That(publishResult.Success, Is.True);

        return contentKey;
    }

    private async Task<IContentType> SetupContentTypeAsync()
    {
        var danish = new LanguageBuilder()
            .WithCultureInfo(DanishCulture)
            .Build();
        await LanguageService.CreateAsync(danish, Constants.Security.SuperUserKey);

        var key = Guid.NewGuid();
        var contentType = new ContentTypeBuilder()
            .WithAlias("variantInvariantAccessContent")
            .WithName("Variant Invariant Access Content")
            .WithKey(key)
            .WithContentVariation(ContentVariation.Culture)
            .AddAllowedContentType()
            .WithKey(key)
            .WithAlias("variantInvariantAccessContent")
            .Done()
            .AddPropertyType()
            .WithAlias("variantValue")
            .WithVariations(ContentVariation.Culture)
            .WithMandatory(true)
            .Done()
            .AddPropertyType()
            .WithAlias("invariantValue")
            .WithVariations(ContentVariation.Nothing)
            .WithMandatory(true)
            .Done()
            .Build();

        contentType.AllowedAsRoot = true;
        await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey);

        return contentType;
    }

    private async Task<IUser> CreateRestrictedUserAsync(
        bool hasAccessToAllLanguages,
        IEnumerable<string> allowedCultures,
        bool hasAccessToInvariantForVariant,
        string suffix)
    {
        var userGroup = UserGroupBuilder.CreateUserGroup(suffix: suffix);
        userGroup.HasAccessToAllLanguages = hasAccessToAllLanguages;
        userGroup.HasAccessToInvariantForVariant = hasAccessToInvariantForVariant;

        foreach (var culture in allowedCultures)
        {
            var language = await LanguageService.GetAsync(culture);
            Assert.That(language, Is.Not.Null, $"Expected language {culture} to exist.");
            userGroup.AddAllowedLanguage(language!.Id);
        }

        var createGroupResult = await UserGroupService.CreateAsync(userGroup, Constants.Security.SuperUserKey);
        Assert.That(createGroupResult.Success, Is.True);

        var user = UserService.CreateUserWithIdentity($"test-{suffix}", $"test-{suffix}@test.com".ToLowerInvariant());
        user.AddGroup(userGroup.ToReadOnlyGroup());
        UserService.Save(user);

        return user;
    }
}
