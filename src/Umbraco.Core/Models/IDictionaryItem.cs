using System.Runtime.Serialization;
using Umbraco.Cms.Core.Models.Entities;

namespace Umbraco.Cms.Core.Models;

/// <summary>
///     Represents a dictionary item for localization.
/// </summary>
public interface IDictionaryItem : ITreeEntity, IEntity, IRememberBeingDirty
{
    /// <summary>
    ///     Gets or Sets the Parent Id of the Dictionary Item
    /// </summary>
    /// <remarks>
    ///     <c>null</c> when the item is located at the root or in a container. Setting a value clears <see cref="ContainerKey" />.
    /// </remarks>
    [DataMember]
    [Obsolete("Use ContainerKey for the containing folder, or ITreeEntity.ParentId for the tree parent. Scheduled for removal in Umbraco 21.")]
    new Guid? ParentId { get; set; }

    /// <summary>
    ///     Gets or sets the key of the container (folder) the dictionary item is located in.
    /// </summary>
    /// <remarks>
    ///     <c>null</c> when the item is located at the root or below another dictionary item. Setting a value clears <see cref="ParentId" />.
    /// </remarks>
    // TODO (V21): Remove the default implementation.
    [DataMember]
    Guid? ContainerKey
    {
        get => null;
        set { }
    }

    /// <summary>
    ///     Gets or sets the Key for the Dictionary Item
    /// </summary>
    [DataMember]
    string ItemKey { get; set; }

    /// <summary>
    ///     Gets or sets a list of translations for the Dictionary Item
    /// </summary>
    [DataMember]
    IEnumerable<IDictionaryTranslation> Translations { get; set; }

    // TODO (V21): Remove the default ITreeEntity implementations below. They exist so implementations of
    // IDictionaryItem written before the item became a tree entity keep compiling, and behave as root items.
    string? ITreeEntity.Name
    {
        get => ItemKey;
        set { }
    }

    int ITreeEntity.CreatorId
    {
        get => 0;
        set { }
    }

    int ITreeEntity.ParentId
    {
        get => Constants.System.Root;
        set { }
    }

    int ITreeEntity.Level
    {
        get => 1;
        set { }
    }

    string ITreeEntity.Path
    {
        get => $"{Constants.System.RootString},{Id}";
        set { }
    }

    int ITreeEntity.SortOrder
    {
        get => 0;
        set { }
    }

    bool ITreeEntity.Trashed => false;

    void ITreeEntity.SetParent(ITreeEntity? parent)
    {
    }
}
