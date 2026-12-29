using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Persistence.Repositories;
using Umbraco.Cms.Infrastructure.Persistence.Dtos;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Umbraco.Cms.Infrastructure.Persistence.Repositories.Implement;

internal sealed class DocumentVersionRepository : ContentVersionRepositoryBase<DocumentDto, DocumentVersionDto>, IDocumentVersionRepository
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentVersionRepository"/> class.
    /// </summary>
    /// <param name="scopeAccessor">An <see cref="IScopeAccessor"/> used to manage the database scope for repository operations.</param>
    /// <param name="appCaches">The application caches.</param>
    public DocumentVersionRepository(IScopeAccessor scopeAccessor, AppCaches appCaches)
        : base(scopeAccessor, appCaches)
    {
    }

    protected override string ContentDtoTableName => DocumentDto.TableName;

    protected override string ContentVersionDtoTableName => DocumentVersionDto.TableName;
}
