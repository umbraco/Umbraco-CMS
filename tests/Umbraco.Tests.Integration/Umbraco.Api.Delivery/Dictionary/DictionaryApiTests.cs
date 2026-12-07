using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Api.Delivery.Controllers;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Tests.Integration.TestServerTest;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Api.Delivery.Dictionary;

/// <summary>
///     Tests the Dictionary APIs of the Delivery API.
/// </summary>
[TestFixture]
internal sealed class DictionaryApiTests : UmbracoTestServerTestBase
{
    private const string DictionaryUrl = "/umbraco/delivery/api/v2/dictionary";

    private IDictionaryItemService DictionaryItemService => GetRequiredService<IDictionaryItemService>();

    private ILanguageService LanguageService => GetRequiredService<ILanguageService>();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
        => builder.AddMvcAndRazor(mvcBuilder => mvcBuilder.AddApplicationPart(typeof(DeliveryApiControllerBase).Assembly));

    public override void Setup()
    {
        InMemoryConfiguration[$"{Constants.Configuration.ConfigDeliveryApi}:Enabled"] = "true";
        InMemoryConfiguration[$"{Constants.Configuration.ConfigDeliveryApi}:Dictionary:Enabled"] = "true";
        base.Setup();
    }

    [Test]
    public async Task Returns_The_Translations_Of_The_Default_Language()
    {
        ILanguage english = await GetDefaultLanguageAsync();
        await CreateDictionaryItemAsync("Greeting", (english, "Hello"));

        JsonElement response = await GetJsonAsync(DictionaryUrl);

        Assert.Multiple(() =>
        {
            Assert.AreEqual(english.IsoCode, response.GetProperty("culture").GetString());
            Assert.AreEqual("Hello", response.GetProperty("translations").GetProperty("Greeting").GetString());
        });
    }

    [Test]
    public async Task Returns_The_Translations_Of_The_Language_In_The_Accept_Language_Header()
    {
        ILanguage english = await GetDefaultLanguageAsync();
        ILanguage danish = await CreateLanguageAsync("da-DK", "Danish");
        await CreateDictionaryItemAsync("Greeting", (english, "Hello"), (danish, "Hej"));

        JsonElement response = await GetJsonAsync(DictionaryUrl, acceptLanguage: "da-dk");

        Assert.Multiple(() =>
        {
            Assert.AreEqual("da-DK", response.GetProperty("culture").GetString());
            Assert.AreEqual("Hej", response.GetProperty("translations").GetProperty("Greeting").GetString());
        });
    }

    [Test]
    public async Task Filters_The_Translations_By_Key_Prefix()
    {
        ILanguage english = await GetDefaultLanguageAsync();
        await CreateDictionaryItemAsync("Header.Title", (english, "Title"));
        await CreateDictionaryItemAsync("Footer.Title", (english, "Footer"));

        JsonElement response = await GetJsonAsync($"{DictionaryUrl}?keyPrefix=header.");

        string[] keys = response.GetProperty("translations").EnumerateObject().Select(x => x.Name).ToArray();
        Assert.That(keys, Is.EquivalentTo(new[] { "Header.Title" }));
    }

    [Test]
    public async Task Returns_The_Translation_Of_A_Dictionary_Item_By_Key()
    {
        ILanguage english = await GetDefaultLanguageAsync();
        await CreateDictionaryItemAsync("Greeting", (english, "Hello"));

        JsonElement response = await GetJsonAsync($"{DictionaryUrl}/item/Greeting");

        Assert.AreEqual("Hello", response.GetProperty("value").GetString());
    }

    [Test]
    public async Task Returns_Not_Found_For_A_Dictionary_Item_Without_A_Translation()
    {
        HttpResponseMessage response = await Client.GetAsync($"{DictionaryUrl}/item/Unknown");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Test]
    public async Task Returns_Not_Found_For_A_Culture_That_Is_Not_A_Language()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, DictionaryUrl);
        request.Headers.Add(Constants.DeliveryApi.HeaderNames.AcceptLanguage, "xx-XX");

        HttpResponseMessage response = await Client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<JsonElement> GetJsonAsync(string url, string? acceptLanguage = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (acceptLanguage is not null)
        {
            request.Headers.Add(Constants.DeliveryApi.HeaderNames.AcceptLanguage, acceptLanguage);
        }

        HttpResponseMessage response = await Client.SendAsync(request);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());

        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
    }

    private async Task<ILanguage> GetDefaultLanguageAsync()
        => (await LanguageService.GetAsync(await LanguageService.GetDefaultIsoCodeAsync()))!;

    private async Task<ILanguage> CreateLanguageAsync(string isoCode, string cultureName)
    {
        Attempt<ILanguage, LanguageOperationStatus> result =
            await LanguageService.CreateAsync(new Language(isoCode, cultureName), Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, $"Failed to create language: {result.Status}");
        return result.Result;
    }

    private async Task CreateDictionaryItemAsync(string key, params (ILanguage Language, string Value)[] translations)
    {
        var item = new DictionaryItem(key)
        {
            Translations = translations.Select(x => (IDictionaryTranslation)new DictionaryTranslation(x.Language, x.Value)).ToList(),
        };
        Attempt<IDictionaryItem, DictionaryItemOperationStatus> result = await DictionaryItemService.CreateAsync(item, Constants.Security.SuperUserKey);
        Assert.IsTrue(result.Success, $"Failed to create dictionary item: {result.Status}");
    }
}

/// <summary>
///     Tests that the Dictionary APIs of the Delivery API are unavailable unless enabled.
/// </summary>
[TestFixture]
internal sealed class DictionaryApiDisabledTests : UmbracoTestServerTestBase
{
    protected override void CustomTestSetup(IUmbracoBuilder builder)
        => builder.AddMvcAndRazor(mvcBuilder => mvcBuilder.AddApplicationPart(typeof(DeliveryApiControllerBase).Assembly));

    public override void Setup()
    {
        InMemoryConfiguration[$"{Constants.Configuration.ConfigDeliveryApi}:Enabled"] = "true";
        base.Setup();
    }

    [Test]
    public async Task Dictionary_APIs_Are_Disabled_By_Default()
    {
        HttpResponseMessage response = await Client.GetAsync("/umbraco/delivery/api/v2/dictionary");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
