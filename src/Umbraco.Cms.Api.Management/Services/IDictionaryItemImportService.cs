using Umbraco.Cms.Api.Management.Services.OperationStatus;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Entities;

namespace Umbraco.Cms.Api.Management.Services;

/// <summary>
/// Represents a service that provides functionality for importing dictionary items into the system.
/// </summary>
public interface IDictionaryItemImportService
{
    /// <summary>
    /// Asynchronously imports a dictionary item from a temporary UDT (Umbraco Dictionary Transfer) file.
    /// </summary>
    /// <param name="temporaryFileKey">The unique key identifying the temporary UDT file to import from.</param>
    /// <param name="parentKey">The optional key of the parent dictionary item or dictionary item folder under which the imported item will be placed. If <c>null</c>, the item is imported at the root level.</param>
    /// <param name="userKey">The key of the user performing the import operation.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation. The result contains an <see cref="Attempt{T}"/> with the imported <see cref="IDictionaryItem"/> (or <c>null</c> if unsuccessful) and the <see cref="DictionaryImportOperationStatus"/> indicating the outcome.</returns>
    Task<Attempt<IDictionaryItem?, DictionaryImportOperationStatus>> ImportDictionaryItemFromUdtFileAsync(Guid temporaryFileKey, Guid? parentKey, Guid userKey);

    /// <summary>
    /// Asynchronously imports a dictionary item or a dictionary item folder from a temporary UDT (Umbraco Dictionary Transfer) file.
    /// </summary>
    /// <param name="temporaryFileKey">The unique key identifying the temporary UDT file to import from.</param>
    /// <param name="parentKey">
    /// The optional key of the parent to import into. A dictionary item can be imported into a dictionary item or a
    /// dictionary item folder, a dictionary item folder only into another dictionary item folder. If <c>null</c>, the
    /// content is imported at the root level.
    /// </param>
    /// <param name="userKey">The key of the user performing the import operation.</param>
    /// <returns>
    /// An <see cref="Attempt{T}"/> with the imported top-level entity — an <see cref="IDictionaryItem"/> or an
    /// <see cref="EntityContainer"/> for a folder — and the <see cref="DictionaryImportOperationStatus"/> indicating the outcome.
    /// </returns>
    // TODO (V21): Remove the default implementation.
    async Task<Attempt<ITreeEntity?, DictionaryImportOperationStatus>> ImportFromUdtFileAsync(Guid temporaryFileKey, Guid? parentKey, Guid userKey)
    {
        Attempt<IDictionaryItem?, DictionaryImportOperationStatus> result = await ImportDictionaryItemFromUdtFileAsync(temporaryFileKey, parentKey, userKey);
        return result.Success
            ? Attempt.SucceedWithStatus<ITreeEntity?, DictionaryImportOperationStatus>(result.Status, result.Result)
            : Attempt.FailWithStatus<ITreeEntity?, DictionaryImportOperationStatus>(result.Status, null);
    }
}
