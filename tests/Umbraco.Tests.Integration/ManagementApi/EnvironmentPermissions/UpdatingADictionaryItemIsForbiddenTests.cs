using System.Linq.Expressions;
using System.Net;
using System.Net.Http.Json;
using NUnit.Framework;
using Umbraco.Cms.Api.Management.Controllers.Dictionary;
using Umbraco.Cms.Api.Management.ViewModels.Dictionary;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Permissions;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Tests.Integration.ManagementApi.EnvironmentPermissions;

/// <summary>
/// Updating a locked dictionary item is denied.
/// </summary>
internal sealed class UpdatingADictionaryItemIsForbiddenTests : EnvironmentPermissionsApiTest<UpdateDictionaryController>
{
    private IDictionaryItemService DictionaryItemService => GetRequiredService<IDictionaryItemService>();

    private Guid _dictionaryKey;

    protected override Expression<Func<UpdateDictionaryController, object>> MethodSelector { get; set; }

    protected override void CustomTestSetup(IUmbracoBuilder builder)
        => builder.EnvironmentPermissionsConfigurators().Add<LockDictionaryItemsConfigurator>();

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        CreateDictionaryItem().GetAwaiter().GetResult();
    }

    private async Task CreateDictionaryItem()
    {
        var dictionaryItem = new DictionaryItem(Constants.System.RootKey, Guid.NewGuid().ToString());
        _dictionaryKey = dictionaryItem.Key;
        var result = await DictionaryItemService.CreateAsync(dictionaryItem, Constants.Security.SuperUserKey);
        Assert.That(result.Success, Is.True);

        MethodSelector = x => x.Update(CancellationToken.None, _dictionaryKey, null);
    }

    [Test]
    public async Task Update_Returns_Forbidden()
    {
        UpdateDictionaryItemRequestModel updateModel = new()
        {
            Name = Guid.NewGuid().ToString(),
            Translations = [new DictionaryItemTranslationModel { IsoCode = "en-US", Translation = "Translated" }],
        };

        var response = await Client.PutAsync(Url, JsonContent.Create(updateModel));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    /// <summary>
    /// Locks dictionary items, and nothing else.
    /// </summary>
    private sealed class LockDictionaryItemsConfigurator : IEnvironmentPermissionsConfigurator
    {
        /// <inheritdoc />
        public void Configure(IEnvironmentPermissionsBuilder builder)
            => builder.Deny(Constants.Permissions.Entities.DictionaryItem.Create, Constants.Permissions.Entities.DictionaryItem.Update, Constants.Permissions.Entities.DictionaryItem.Delete);
    }
}
