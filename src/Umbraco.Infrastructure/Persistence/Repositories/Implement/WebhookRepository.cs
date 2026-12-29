using Microsoft.Extensions.DependencyInjection;
using NPoco;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Persistence.Factories;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Extensions;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;

/// <summary>
/// Represents a repository responsible for managing webhook entities within the persistence layer of Umbraco CMS.
/// </summary>
public class WebhookRepository : RepositoryBase, IWebhookRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WebhookRepository"/> class.
    /// </summary>
    /// <param name="scopeAccessor">Provides access to the current database scope for repository operations.</param>
    /// <param name="appCaches">The application caches.</param>
    public WebhookRepository(IScopeAccessor scopeAccessor, AppCaches appCaches)
        : base(scopeAccessor, appCaches)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WebhookRepository"/> class.
    /// </summary>
    /// <param name="scopeAccessor">Provides access to the current database scope for repository operations.</param>
    [Obsolete("Please use the constructor with all parameters. Scheduled for removal in Umbraco 22.")]
    public WebhookRepository(IScopeAccessor scopeAccessor)
        : this(
            scopeAccessor,
            StaticServiceProvider.Instance.GetRequiredService<AppCaches>())
    {
    }

    /// <summary>
    /// Asynchronously retrieves a paged list of webhooks.
    /// </summary>
    /// <param name="skip">The number of webhooks to skip before starting to collect the result set.</param>
    /// <param name="take">The maximum number of webhooks to return.</param>
    /// <returns>A task representing the asynchronous operation. The task result contains a <see cref="PagedModel{IWebhook}"/> with the requested webhooks and the total count.</returns>
    public async Task<PagedModel<IWebhook>> GetAllAsync(int skip, int take)
    {
        Sql<ISqlContext> sql = Sql()
            .Select<WebhookDto>()
            .From<WebhookDto>();

        List<WebhookDto> webhookDtos = await Database.FetchAsync<WebhookDto>(sql);

        return new PagedModel<IWebhook>
        {
            Items = await DtosToEntities(webhookDtos.Skip(skip).Take(take)),
            Total = webhookDtos.Count,
        };
    }

    /// <summary>
    /// Asynchronously creates and persists a new webhook entity in the database.
    /// </summary>
    /// <param name="webhook">The <see cref="IWebhook"/> instance to create and persist.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains the <see cref="IWebhook"/> instance with its identifier populated after creation.
    /// </returns>
    public async Task<IWebhook> CreateAsync(IWebhook webhook)
    {
        webhook.AddingEntity();
        WebhookDto webhookDto = WebhookFactory.BuildDto(webhook);

        var result = await Database.InsertAsync(webhookDto);

        var id = Convert.ToInt32(result);
        webhook.Id = id;

        await Database.InsertBulkAsync(WebhookFactory.BuildEvent2WebhookDto(webhook));
        await Database.InsertBulkAsync(WebhookFactory.BuildEntityKey2WebhookDto(webhook));
        await Database.InsertBulkAsync(WebhookFactory.BuildHeaders2WebhookDtos(webhook));

        return webhook;
    }

    /// <summary>
    /// Gets a webhook entity asynchronously by its unique key.
    /// </summary>
    /// <param name="key">The unique identifier of the webhook to retrieve.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the webhook entity if found; otherwise, null.</returns>
    public async Task<IWebhook?> GetAsync(Guid key)
    {
        Sql<ISqlContext> sql = Sql()
            .Select<WebhookDto>()
            .From<WebhookDto>()
            .Where<WebhookDto>(x => x.Key == key);

        WebhookDto? webhookDto = await Database.FirstOrDefaultAsync<WebhookDto>(sql);

        return webhookDto is null ? null : await DtoToEntity(webhookDto);
    }

    /// <summary>
    /// Asynchronously retrieves a paged collection of webhooks matching the specified unique identifiers.
    /// </summary>
    /// <param name="keys">A collection of unique webhook identifiers to retrieve. If empty or null, an empty result is returned.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains a <see cref="PagedModel{IWebhook}"/> with the matching webhooks and the total count.
    /// </returns>
    public async Task<PagedModel<IWebhook>> GetByIdsAsync(IEnumerable<Guid> keys)
    {
        Sql<ISqlContext> sql = Sql()
            .Select<WebhookDto>()
            .From<WebhookDto>()
            .WhereIn<WebhookDto>(x => x.Key, keys);

        List<WebhookDto> webhookDtos = await Database.FetchAsync<WebhookDto>(sql);

        return new PagedModel<IWebhook>
        {
            Items = await DtosToEntities(webhookDtos),
            Total = webhookDtos.Count,
        };
    }

    /// <summary>
    /// Asynchronously retrieves a collection of webhooks associated with the specified event alias.
    /// </summary>
    /// <param name="alias">The event alias to filter webhooks by.</param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains a <see cref="PagedModel{IWebhook}"/>,
    /// where <c>Items</c> are the webhooks matching the alias and <c>Total</c> is the total count of such webhooks.
    /// </returns>
    public async Task<PagedModel<IWebhook>> GetByAliasAsync(string alias)
    {
        Sql<ISqlContext> sql = Sql()
            .SelectAll()
            .From<WebhookDto>()
            .InnerJoin<Webhook2EventsDto>()
            .On<WebhookDto, Webhook2EventsDto>(left => left.Id, right => right.WebhookId)
            .Where<Webhook2EventsDto>(x => x.Event == alias);

        List<WebhookDto> webhookDtos = await Database.FetchAsync<WebhookDto>(sql);

        return new PagedModel<IWebhook>
        {
            Items = await DtosToEntities(webhookDtos),
            Total = webhookDtos.Count,
        };
    }

    /// <summary>
    /// Deletes the specified webhook asynchronously.
    /// </summary>
    /// <param name="webhook">The webhook to delete.</param>
    /// <returns>A task representing the asynchronous delete operation.</returns>
    public async Task DeleteAsync(IWebhook webhook)
    {
        // Queued requests reference the webhook by key without a foreign key, so they don't cascade.
        Sql<ISqlContext> deleteRequestsSql = Sql()
            .Delete<WebhookRequestDto>()
            .Where<WebhookRequestDto>(x => x.WebhookKey == webhook.Key);
        await Database.ExecuteAsync(deleteRequestsSql);

        Sql<ISqlContext> sql = Sql()
            .Delete<WebhookDto>()
            .Where<WebhookDto>(x => x.Key == webhook.Key);
        await Database.ExecuteAsync(sql);
    }

    /// <summary>
    /// Asynchronously updates the specified webhook and its related references in the database.
    /// </summary>
    /// <param name="webhook">The webhook entity to update.</param>
    /// <returns>A task that represents the asynchronous update operation.</returns>
    public async Task UpdateAsync(IWebhook webhook)
    {
        webhook.UpdatingEntity();
        WebhookDto dto = WebhookFactory.BuildDto(webhook);
        await Database.UpdateAsync(dto);

        // Delete and re-insert the many to one references (event & entity keys)
        DeleteManyToOneReferences(dto.Id);
        InsertManyToOneReferences(webhook);
    }

    private void DeleteManyToOneReferences(int webhookId)
    {
        Sql<ISqlContext> sql = Sql()
            .Delete<Webhook2ContentTypeKeysDto>()
            .Where<Webhook2ContentTypeKeysDto>(x => x.WebhookId == webhookId);
        Database.Execute(sql);

        sql = Sql()
            .Delete<Webhook2EventsDto>()
            .Where<Webhook2EventsDto>(x => x.WebhookId == webhookId);
        Database.Execute(sql);

        sql = Sql()
            .Delete<Webhook2HeadersDto>()
            .Where<Webhook2HeadersDto>(x => x.WebhookId == webhookId);
        Database.Execute(sql);
    }

    private void InsertManyToOneReferences(IWebhook webhook)
    {
        IEnumerable<Webhook2ContentTypeKeysDto> buildEntityKey2WebhookDtos = WebhookFactory.BuildEntityKey2WebhookDto(webhook);
        IEnumerable<Webhook2EventsDto> buildEvent2WebhookDtos = WebhookFactory.BuildEvent2WebhookDto(webhook);
        IEnumerable<Webhook2HeadersDto> header2WebhookDtos = WebhookFactory.BuildHeaders2WebhookDtos(webhook);

        Database.InsertBulkAsync(buildEntityKey2WebhookDtos);
        Database.InsertBulkAsync(buildEvent2WebhookDtos);
        Database.InsertBulkAsync(header2WebhookDtos);
    }

    private async Task<IEnumerable<IWebhook>> DtosToEntities(IEnumerable<WebhookDto> dtos)
    {
        List<IWebhook> result = new();

        foreach (WebhookDto webhook in dtos)
        {
            result.Add(await DtoToEntity(webhook));
        }

        return result;
    }

    private async Task<IWebhook> DtoToEntity(WebhookDto dto)
    {
        Sql<ISqlContext> sql = Sql()
            .Select<Webhook2ContentTypeKeysDto>()
            .From<Webhook2ContentTypeKeysDto>()
            .Where<Webhook2ContentTypeKeysDto>(x => x.WebhookId == dto.Id);
        List<Webhook2ContentTypeKeysDto> webhookEntityKeyDtos = await Database.FetchAsync<Webhook2ContentTypeKeysDto>(sql);

        sql = Sql()
            .Select<Webhook2EventsDto>()
            .From<Webhook2EventsDto>()
            .Where<Webhook2EventsDto>(x => x.WebhookId == dto.Id);
        List<Webhook2EventsDto> event2WebhookDtos = await Database.FetchAsync<Webhook2EventsDto>(sql);

        sql = Sql()
            .Select<Webhook2HeadersDto>()
            .From<Webhook2HeadersDto>()
            .Where<Webhook2HeadersDto>(x => x.WebhookId == dto.Id);
        List<Webhook2HeadersDto> headersWebhookDtos = await Database.FetchAsync<Webhook2HeadersDto>(sql);

        Webhook entity = WebhookFactory.BuildEntity(dto, webhookEntityKeyDtos, event2WebhookDtos, headersWebhookDtos);

        return entity;
    }
}
