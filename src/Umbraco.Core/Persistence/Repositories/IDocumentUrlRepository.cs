using Umbraco.Cms.Core.Models;

namespace Umbraco.Cms.Core.Persistence.Repositories;

/// <summary>
///     Represents a repository for document URL segment entities.
/// </summary>
public interface IDocumentUrlRepository
{
    /// <summary>
    ///     Saves a collection of published document URL segments.
    /// </summary>
    /// <param name="publishedDocumentUrlSegments">The URL segments to save.</param>
    void Save(IEnumerable<PublishedDocumentUrlSegment> publishedDocumentUrlSegments);

    /// <summary>
    ///     Gets all published document URL segments.
    /// </summary>
    /// <returns>A collection of all published document URL segments.</returns>
    IEnumerable<PublishedDocumentUrlSegment> GetAll();

    /// <summary>
    ///     Deletes document URL segments by document keys.
    /// </summary>
    /// <param name="select">The document keys for which to delete URL segments.</param>
    void DeleteByDocumentKey(IEnumerable<Guid> select);

    /// <summary>
    ///     Gets the keys of documents that are missing URL segment rows they should have.
    /// </summary>
    /// <returns>
    ///     The keys of documents that are not trashed and have no draft URL segment row, or that are published
    ///     (in at least one culture, for a culture variant document) without a published URL segment row for it.
    ///     A culture variant document's rows are per language, so one that has a row without a language is included
    ///     as well.
    /// </returns>
    /// <remarks>
    ///     The result identifies candidates for a repair: it may include documents whose segments turn out to be
    ///     complete once computed, but it must not leave out a document with a missing row. The default implementation
    ///     returns no documents.
    /// </remarks>
    // TODO (V20): Remove the default implementation.
    IEnumerable<Guid> GetDocumentKeysWithMissingUrlSegments() => [];
}
