// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Scoping;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;
using IScope = Umbraco.Cms.Infrastructure.Scoping.IScope;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Scoping;

/// <summary>
///     The EF Core repositories keep uncommitted entities out of the global caches: a write switches every entity type
///     it changes to the scope's own cache, in each shape of scope a repository can run in.
/// </summary>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest)]
internal sealed class EFCoreScopedRepositoryCacheTests : UmbracoIntegrationTest
{
    public enum ScopeShape
    {
        CoreScope,
        RootEFCoreScope,
        NestedEFCoreScope,
    }

    private IContentTypeService ContentTypeService => GetRequiredService<IContentTypeService>();

    private IMemberGroupRepository MemberGroupRepository => GetRequiredService<IMemberGroupRepository>();

    private ILanguageRepository LanguageRepository => GetRequiredService<ILanguageRepository>();

    protected override void ConfigureTestServices(IServiceCollection services)
        => services.AddUnique(new AppCaches(
            new DeepCloneAppCache(new ObjectCacheAppCache()),
            NoAppCache.Instance,
            new IsolatedCaches(_ => new DeepCloneAppCache(new ObjectCacheAppCache()))));

    [TestCase(ScopeShape.CoreScope)]
    [TestCase(ScopeShape.RootEFCoreScope)]
    [TestCase(ScopeShape.NestedEFCoreScope)]
    public async Task An_Entity_Updated_In_A_Scope_That_Rolls_Back_Is_Served_As_Committed_Afterwards(ScopeShape shape)
    {
        IMemberGroup group = await CreateCachedGroupAsync("Editors");

        await InScopeAsync(shape, complete: false, async () =>
        {
            group.Name = "Writers";
            await MemberGroupRepository.SaveAsync(group, CancellationToken.None);
            await MemberGroupRepository.GetAsync(group.Key, CancellationToken.None);
        });

        IMemberGroup? afterRollback = await ReadGroupAsync(group.Key);
        Assert.That(afterRollback?.Name, Is.EqualTo("Editors"));
    }

    [TestCase(ScopeShape.CoreScope)]
    [TestCase(ScopeShape.RootEFCoreScope)]
    [TestCase(ScopeShape.NestedEFCoreScope)]
    public async Task An_Entity_Updated_In_A_Scope_That_Completes_Is_Served_Updated_Afterwards(ScopeShape shape)
    {
        IMemberGroup group = await CreateCachedGroupAsync("Editors");

        await InScopeAsync(shape, complete: true, async () =>
        {
            group.Name = "Writers";
            await MemberGroupRepository.SaveAsync(group, CancellationToken.None);
            await MemberGroupRepository.GetAsync(group.Key, CancellationToken.None);
        });

        IMemberGroup? afterCommit = await ReadGroupAsync(group.Key);
        Assert.That(afterCommit?.Name, Is.EqualTo("Writers"));
    }

    [TestCase(ScopeShape.CoreScope)]
    [TestCase(ScopeShape.RootEFCoreScope)]
    [TestCase(ScopeShape.NestedEFCoreScope)]
    public async Task An_Entity_Deleted_In_A_Scope_That_Rolls_Back_Is_Still_Served_Afterwards(ScopeShape shape)
    {
        IMemberGroup group = await CreateCachedGroupAsync("Editors");
        var cachedGloballyWhileOpen = false;

        await InScopeAsync(shape, complete: false, async () =>
        {
            await MemberGroupRepository.DeleteAsync(group, CancellationToken.None);
            await MemberGroupRepository.GetAsync(group.Key, CancellationToken.None);
            cachedGloballyWhileOpen = IsInGlobalCache<IMemberGroup>(group.Key);
        });

        IMemberGroup? afterRollback = await ReadGroupAsync(group.Key);
        Assert.Multiple(() =>
        {
            Assert.That(cachedGloballyWhileOpen, Is.True, "other scopes keep being served the committed entity");
            Assert.That(afterRollback, Is.Not.Null);
        });
    }

    [TestCase(ScopeShape.CoreScope)]
    [TestCase(ScopeShape.RootEFCoreScope)]
    [TestCase(ScopeShape.NestedEFCoreScope)]
    public async Task An_Entity_Deleted_In_A_Scope_That_Completes_Is_Not_Served_Afterwards(ScopeShape shape)
    {
        IMemberGroup group = await CreateCachedGroupAsync("Editors");

        await InScopeAsync(shape, complete: true, () => MemberGroupRepository.DeleteAsync(group, CancellationToken.None));

        var cachedGloballyAfterCommit = IsInGlobalCache<IMemberGroup>(group.Key);
        IMemberGroup? afterCommit = await ReadGroupAsync(group.Key);
        Assert.Multiple(() =>
        {
            Assert.That(cachedGloballyAfterCommit, Is.False);
            Assert.That(afterCommit, Is.Null);
        });
    }

    [Test]
    public async Task An_Entity_Read_After_Another_Repository_Marked_Its_Type_Is_Cached_In_The_Scope_Cache()
    {
        ContentType contentType = await CreateContentTypeAsync(ContentTypeBuilder.CreateBasicContentType());
        Content content = await CreateDocumentAsync(contentType);
        AppCaches.IsolatedCaches.ClearCache<IContent>();
        IDataTypeService dataTypeService = GetRequiredService<IDataTypeService>();

        using IScope scope = ScopeProvider.CreateScope();
        IDataType dataType = (await dataTypeService.GetAsync(Constants.DataTypes.Guids.TextstringGuid))!;
        dataType.Name = "Updated name";
        Assert.That((await dataTypeService.UpdateAsync(dataType, Constants.Security.SuperUserKey)).Success, Is.True);

        IContent? read = await GetRequiredService<IDocumentRepository>().GetAsync(content.Key, CancellationToken.None);

        IAppPolicyCache globalCache = AppCaches.IsolatedCaches.GetOrCreate<IContent>();
        Assert.Multiple(() =>
        {
            Assert.That(read, Is.Not.Null);
            Assert.That(Contains(((Scope)scope).GetRepositoryCache<IContent>(globalCache), content.Key), Is.True);
            Assert.That(IsInGlobalCache<IContent>(content.Key), Is.False);
        });
    }

    [TestCase(ScopeShape.CoreScope, true)]
    [TestCase(ScopeShape.RootEFCoreScope, true)]
    [TestCase(ScopeShape.NestedEFCoreScope, true)]
    [TestCase(ScopeShape.CoreScope, false)]
    public async Task A_Language_Deleted_In_A_Scope_That_Rolls_Back_Is_Still_Found_By_Its_Iso_Code(ScopeShape shape, bool committedLanguagesAreCached)
    {
        Language language = await CreateCachedLanguageAsync("da-DK", "Danish");
        if (committedLanguagesAreCached is false)
        {
            AppCaches.IsolatedCaches.ClearCache<ILanguage>();
        }

        await InScopeAsync(shape, complete: false, () => LanguageRepository.DeleteAsync(language, CancellationToken.None));

        (Guid? key, ILanguage? found) = await FindByIsoCodeAsync("da-DK");
        Assert.Multiple(() =>
        {
            Assert.That(key, Is.EqualTo(language.Key));
            Assert.That(found?.Key, Is.EqualTo(language.Key));
        });
    }

    [TestCase(ScopeShape.CoreScope)]
    [TestCase(ScopeShape.RootEFCoreScope)]
    [TestCase(ScopeShape.NestedEFCoreScope)]
    public async Task A_Language_Given_Another_Iso_Code_In_A_Scope_That_Rolls_Back_Is_Found_By_Its_Committed_Iso_Code_Only(ScopeShape shape)
    {
        Language language = await CreateCachedLanguageAsync("da-DK", "Danish");

        await InScopeAsync(shape, complete: false, async () =>
        {
            language.IsoCode = "sv-SE";
            await LanguageRepository.SaveAsync(language, CancellationToken.None);
        });

        (Guid? committedKey, ILanguage? committed) = await FindByIsoCodeAsync("da-DK");
        (Guid? uncommittedKey, _) = await FindByIsoCodeAsync("sv-SE");
        string? isoCode = null;
        await InScopeAsync(ScopeShape.RootEFCoreScope, complete: true, async () => isoCode = await LanguageRepository.GetIsoCodeByKeyAsync(language.Key, throwOnNotFound: false));
        Assert.Multiple(() =>
        {
            Assert.That(committedKey, Is.EqualTo(language.Key));
            Assert.That(committed?.IsoCode, Is.EqualTo("da-DK"));
            Assert.That(uncommittedKey, Is.Null);
            Assert.That(isoCode, Is.EqualTo("da-DK"));
        });
    }

    [TestCase(ScopeShape.CoreScope)]
    [TestCase(ScopeShape.RootEFCoreScope)]
    [TestCase(ScopeShape.NestedEFCoreScope)]
    public async Task A_Language_Created_In_A_Scope_That_Rolls_Back_Is_Not_Found_By_Its_Iso_Code(ScopeShape shape)
    {
        await InScopeAsync(ScopeShape.RootEFCoreScope, complete: true, () => LanguageRepository.GetAllAsync(CancellationToken.None));

        await InScopeAsync(shape, complete: false, () => LanguageRepository.SaveAsync(new Language("da-DK", "Danish"), CancellationToken.None));

        Guid? key = Guid.Empty;
        await InScopeAsync(ScopeShape.RootEFCoreScope, complete: true, async () => key = await LanguageRepository.GetKeyByIsoCodeAsync("da-DK", throwOnNotFound: false));
        Assert.That(key, Is.Null);
    }

    [Test]
    public async Task Sorting_Documents_Switches_Documents_To_The_Scope_Cache()
    {
        ContentType contentType = await CreateContentTypeAsync(ContentTypeBuilder.CreateBasicContentType());
        Content first = await CreateDocumentAsync(contentType);
        Content second = await CreateDocumentAsync(contentType);

        using IScope scope = ScopeProvider.CreateScope();
        Assert.That(UsesScopeCache<IContent>(scope), Is.False);

        await GetRequiredService<IDocumentRepository>().UpdateSortOrderAsync([second.Key, first.Key], CancellationToken.None);

        Assert.That(UsesScopeCache<IContent>(scope), Is.True);
    }

    [Test]
    public async Task Updating_A_Content_Type_Switches_Content_And_Elements_To_The_Scope_Cache()
    {
        ContentType contentType = await CreateContentTypeAsync(ContentTypeBuilder.CreateBasicContentType());

        using IScope scope = ScopeProvider.CreateScope();
        Assert.That(UsesScopeCache<IContent>(scope), Is.False);

        contentType.Name = "Updated";
        await GetRequiredService<IContentTypeRepository>().SaveAsync(contentType, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(UsesScopeCache<IContentType>(scope), Is.True);
            Assert.That(UsesScopeCache<IContentTypeComposition>(scope), Is.True);
            Assert.That(UsesScopeCache<IContent>(scope), Is.True);
            Assert.That(UsesScopeCache<IElement>(scope), Is.True);
        });
    }

    [Test]
    public async Task Deleting_A_Content_Type_Switches_Content_Elements_And_User_Groups_To_The_Scope_Cache()
    {
        ContentType contentType = await CreateContentTypeAsync(ContentTypeBuilder.CreateBasicContentType());

        using IScope scope = ScopeProvider.CreateScope();
        Assert.That(UsesScopeCache<IContent>(scope), Is.False);

        await GetRequiredService<IContentTypeRepository>().DeleteAsync(contentType, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(UsesScopeCache<IContentType>(scope), Is.True);
            Assert.That(UsesScopeCache<IContentTypeComposition>(scope), Is.True);
            Assert.That(UsesScopeCache<IContent>(scope), Is.True);
            Assert.That(UsesScopeCache<IElement>(scope), Is.True);
            Assert.That(UsesScopeCache<IUserGroup>(scope), Is.True);
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Updating_Or_Deleting_A_Media_Type_Switches_Media_To_The_Scope_Cache(bool delete)
    {
        MediaType mediaType = MediaTypeBuilder.CreateSimpleMediaType("scopedMediaType", "Scoped media type");
        Assert.That((await GetRequiredService<IMediaTypeService>().CreateAsync(mediaType, Constants.Security.SuperUserKey)).Success, Is.True);
        IMediaTypeRepository repository = GetRequiredService<IMediaTypeRepository>();

        using IScope scope = ScopeProvider.CreateScope();
        Assert.That(UsesScopeCache<IMedia>(scope), Is.False);

        if (delete)
        {
            await repository.DeleteAsync(mediaType, CancellationToken.None);
        }
        else
        {
            mediaType.Name = "Updated";
            await repository.SaveAsync(mediaType, CancellationToken.None);
        }

        Assert.Multiple(() =>
        {
            Assert.That(UsesScopeCache<IContentTypeComposition>(scope), Is.True);
            Assert.That(UsesScopeCache<IMedia>(scope), Is.True);
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Updating_Or_Deleting_A_Member_Type_Switches_Members_To_The_Scope_Cache(bool delete)
    {
        MemberType memberType = MemberTypeBuilder.CreateSimpleMemberType();
        Assert.That((await GetRequiredService<IMemberTypeService>().CreateAsync(memberType, Constants.Security.SuperUserKey)).Success, Is.True);
        IMemberTypeRepository repository = GetRequiredService<IMemberTypeRepository>();

        using IScope scope = ScopeProvider.CreateScope();
        Assert.That(UsesScopeCache<IMember>(scope), Is.False);

        if (delete)
        {
            await repository.DeleteAsync(memberType, CancellationToken.None);
        }
        else
        {
            memberType.Name = "Updated";
            await repository.SaveAsync(memberType, CancellationToken.None);
        }

        Assert.Multiple(() =>
        {
            Assert.That(UsesScopeCache<IContentTypeComposition>(scope), Is.True);
            Assert.That(UsesScopeCache<IMember>(scope), Is.True);
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Updating_Or_Deleting_A_Template_Switches_Content_Types_And_Content_To_The_Scope_Cache(bool delete)
    {
        Template template = TemplateBuilder.CreateTextPageTemplate("scopedTemplate");
        Assert.That((await GetRequiredService<ITemplateService>().CreateAsync(template, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);
        ITemplateRepository repository = GetRequiredService<ITemplateRepository>();

        using IScope scope = ScopeProvider.CreateScope();
        Assert.That(UsesScopeCache<IContent>(scope), Is.False);

        if (delete)
        {
            await repository.DeleteAsync(template, CancellationToken.None);
        }
        else
        {
            template.Name = "Updated";
            await repository.SaveAsync(template, CancellationToken.None);
        }

        Assert.Multiple(() =>
        {
            Assert.That(UsesScopeCache<IContentTypeComposition>(scope), Is.True);
            Assert.That(UsesScopeCache<IContentType>(scope), Is.True);
            Assert.That(UsesScopeCache<IContent>(scope), Is.True);
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Updating_Or_Deleting_A_Language_Switches_What_Is_Built_With_Languages_To_The_Scope_Cache(bool delete)
    {
        ILanguage language = new Language("da-DK", "Danish");
        Assert.That((await GetRequiredService<ILanguageService>().CreateAsync(language, Constants.Security.SuperUserKey)).Success, Is.True);
        ILanguageRepository repository = GetRequiredService<ILanguageRepository>();

        using IScope scope = ScopeProvider.CreateScope();
        Assert.That(UsesScopeCache<IDictionaryItem>(scope), Is.False);

        if (delete)
        {
            await repository.DeleteAsync(language, CancellationToken.None);
        }
        else
        {
            language.CultureName = "Updated";
            await repository.SaveAsync(language, CancellationToken.None);
        }

        Assert.Multiple(() =>
        {
            Assert.That(UsesScopeCache<IDictionaryItem>(scope), Is.True);
            Assert.That(UsesScopeCache<IDomain>(scope), Is.True);
            Assert.That(UsesScopeCache<IContent>(scope), Is.True);
            Assert.That(UsesScopeCache<IElement>(scope), Is.True);
            Assert.That(UsesScopeCache<PublicAccessEntry>(scope), Is.True);
        });
    }

    [Test]
    public async Task Deleting_A_Document_Switches_Domains_Public_Access_Users_And_User_Groups_To_The_Scope_Cache()
    {
        ContentType contentType = await CreateContentTypeAsync(ContentTypeBuilder.CreateBasicContentType());
        Content content = await CreateDocumentAsync(contentType);

        using IScope scope = ScopeProvider.CreateScope();
        Assert.That(UsesScopeCache<IDomain>(scope), Is.False);

        await GetRequiredService<IDocumentRepository>().DeleteAsync(content, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(UsesScopeCache<IContent>(scope), Is.True);
            Assert.That(UsesScopeCache<IDomain>(scope), Is.True);
            Assert.That(UsesScopeCache<PublicAccessEntry>(scope), Is.True);
            Assert.That(UsesScopeCache<IUser>(scope), Is.True);
            Assert.That(UsesScopeCache<IUserGroup>(scope), Is.True);
        });
    }

    [Test]
    public async Task Deleting_An_Element_Switches_Public_Access_Users_And_User_Groups_To_The_Scope_Cache()
    {
        ContentType elementType = await CreateContentTypeAsync(ContentTypeBuilder.CreateBasicElementType());
        var element = new Element("Scoped element", elementType);
        Assert.That((await GetRequiredService<IElementService>().SaveAsync(element, Constants.Security.SuperUserKey, null, CancellationToken.None)).Success, Is.True);

        using IScope scope = ScopeProvider.CreateScope();
        Assert.That(UsesScopeCache<IUser>(scope), Is.False);

        await GetRequiredService<IElementRepository>().DeleteAsync(element, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(UsesScopeCache<IElement>(scope), Is.True);
            Assert.That(UsesScopeCache<PublicAccessEntry>(scope), Is.True);
            Assert.That(UsesScopeCache<IUser>(scope), Is.True);
            Assert.That(UsesScopeCache<IUserGroup>(scope), Is.True);
        });
    }

    [Test]
    public async Task Deleting_Media_Switches_Users_And_User_Groups_To_The_Scope_Cache()
    {
        IMediaType mediaType = (await GetRequiredService<IMediaTypeService>().GetAsync(Constants.Conventions.MediaTypes.Image))!;
        IMedia media = new MediaBuilder().WithName("Scoped media").WithMediaType(mediaType).Build();
        Assert.That((await GetRequiredService<IMediaService>().SaveAsync(media, Constants.Security.SuperUserKey, CancellationToken.None)).Success, Is.True);

        using IScope scope = ScopeProvider.CreateScope();
        Assert.That(UsesScopeCache<IUser>(scope), Is.False);

        await GetRequiredService<IMediaRepository>().DeleteAsync(media, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(UsesScopeCache<IMedia>(scope), Is.True);
            Assert.That(UsesScopeCache<IUser>(scope), Is.True);
            Assert.That(UsesScopeCache<IUserGroup>(scope), Is.True);
        });
    }

    private bool UsesScopeCache<T>(IScope scope)
    {
        IAppPolicyCache globalCache = AppCaches.IsolatedCaches.GetOrCreate<T>();
        return ReferenceEquals(((Scope)scope).GetRepositoryCache<T>(globalCache), globalCache) is false;
    }

    private bool IsInGlobalCache<T>(Guid key)
        where T : class, IEntity
        => Contains(AppCaches.IsolatedCaches.GetOrCreate<T>(), key);

    private static bool Contains(IAppPolicyCache cache, Guid key)
        => cache.SearchByKey(string.Empty).OfType<IEntity>().Any(entity => entity.Key == key);

    private async Task<ContentType> CreateContentTypeAsync(ContentType contentType)
    {
        Assert.That((await ContentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey)).Success, Is.True);
        return contentType;
    }

    private async Task<Content> CreateDocumentAsync(IContentType contentType)
    {
        Content content = ContentBuilder.CreateBasicContent(contentType);
        Assert.That((await GetRequiredService<IContentService>().SaveAsync(content, Constants.Security.SuperUserKey, null, CancellationToken.None)).Success, Is.True);
        return content;
    }

    private async Task<IMemberGroup> CreateCachedGroupAsync(string name)
    {
        var group = new MemberGroup { Name = name, CreatorId = -1 };
        await InScopeAsync(ScopeShape.RootEFCoreScope, complete: true, () => MemberGroupRepository.SaveAsync(group, CancellationToken.None));
        await ReadGroupAsync(group.Key);
        Assert.That(IsInGlobalCache<IMemberGroup>(group.Key), Is.True, "precondition: the committed group is in the global cache");
        return group;
    }

    private async Task<IMemberGroup?> ReadGroupAsync(Guid key)
    {
        IMemberGroup? group = null;
        await InScopeAsync(ScopeShape.RootEFCoreScope, complete: true, async () => group = await MemberGroupRepository.GetAsync(key, CancellationToken.None));
        return group;
    }

    private async Task<Language> CreateCachedLanguageAsync(string isoCode, string cultureName)
    {
        Language language = new(isoCode, cultureName);
        Assert.That((await GetRequiredService<ILanguageService>().CreateAsync(language, Constants.Security.SuperUserKey)).Success, Is.True);
        await InScopeAsync(ScopeShape.RootEFCoreScope, complete: true, () => LanguageRepository.GetByIsoCodeAsync(isoCode));
        return language;
    }

    private async Task<(Guid? Key, ILanguage? Language)> FindByIsoCodeAsync(string isoCode)
    {
        Guid? key = null;
        ILanguage? language = null;
        await InScopeAsync(ScopeShape.RootEFCoreScope, complete: true, async () =>
        {
            key = await LanguageRepository.GetKeyByIsoCodeAsync(isoCode, throwOnNotFound: false);
            language = await LanguageRepository.GetByIsoCodeAsync(isoCode);
        });

        return (key, language);
    }

    private async Task InScopeAsync(ScopeShape shape, bool complete, Func<Task> action)
    {
        switch (shape)
        {
            case ScopeShape.CoreScope:
            {
                using ICoreScope scope = GetRequiredService<ICoreScopeProvider>().CreateCoreScope();
                await action();
                if (complete)
                {
                    scope.Complete();
                }

                break;
            }

            case ScopeShape.RootEFCoreScope:
            {
                using IEFCoreScope<UmbracoDbContext> scope = NewScopeProvider.CreateScope();
                await action();
                if (complete)
                {
                    scope.Complete();
                }

                break;
            }

            case ScopeShape.NestedEFCoreScope:
            {
                using IEFCoreScope<UmbracoDbContext> outer = NewScopeProvider.CreateScope();
                using (IEFCoreScope<UmbracoDbContext> inner = NewScopeProvider.CreateScope())
                {
                    await action();
                    inner.Complete();
                }

                if (complete)
                {
                    outer.Complete();
                }

                break;
            }

            default:
                throw new ArgumentOutOfRangeException(nameof(shape));
        }
    }
}
