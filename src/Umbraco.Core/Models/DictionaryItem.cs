using System.Runtime.Serialization;
using Umbraco.Cms.Core.Models.Entities;
using Umbraco.Extensions;

namespace Umbraco.Cms.Core.Models;

/// <summary>
///     Represents a Dictionary Item
/// </summary>
[Serializable]
[DataContract(IsReference = true)]
public class DictionaryItem : EntityBase, IDictionaryItem
{
    /// <summary>
    ///     The property name used for change tracking of the tree parent (<see cref="ITreeEntity.ParentId" />).
    /// </summary>
    /// <remarks>
    ///     Distinct from the name of <see cref="ParentId" />, which tracks the parent dictionary item key.
    /// </remarks>
    public const string TreeParentIdPropertyName = "TreeParentId";

    // Kept as a literal so the setters of non-obsolete members can track changes without referencing the obsolete ParentId.
    private const string ParentIdPropertyName = "ParentId";

    // Custom comparer for enumerable
    private static readonly DelegateEqualityComparer<IEnumerable<IDictionaryTranslation>>
        DictionaryTranslationComparer =
            new(
                (enumerable, translations) => enumerable.UnsortedSequenceEqual(translations),
                enumerable => enumerable.GetHashCode());

    private string _itemKey;
    private Guid? _parentId;
    private Guid? _containerKey;
    private IEnumerable<IDictionaryTranslation> _translations;

    private int _creatorId;
    private int _treeParentId = Constants.System.Root;
    private bool _hasTreeParentId = true;
    private ITreeEntity? _treeParent;
    private int _level = 1;
    private string _path = string.Empty;
    private int _sortOrder;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DictionaryItem" /> class with the specified key.
    /// </summary>
    /// <param name="itemKey">The key for the dictionary item.</param>
    public DictionaryItem(string itemKey)
        : this(null, itemKey)
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="DictionaryItem" /> class with a parent and key.
    /// </summary>
    /// <param name="parentId">The unique identifier of the parent dictionary item.</param>
    /// <param name="itemKey">The key for the dictionary item.</param>
    public DictionaryItem(Guid? parentId, string itemKey)
    {
        _parentId = parentId;
        _itemKey = itemKey;
        _translations = new List<IDictionaryTranslation>();
    }

    /// <inheritdoc />
    [DataMember]
    [Obsolete("Use ContainerKey for the containing folder, or ITreeEntity.ParentId for the tree parent. Scheduled for removal in Umbraco 21.")]
    public Guid? ParentId
    {
        get => _parentId;
        set
        {
            SetPropertyValueAndDetectChanges(value, ref _parentId, ParentIdPropertyName);
            if (value.HasValue)
            {
                SetPropertyValueAndDetectChanges(null, ref _containerKey, nameof(ContainerKey));
            }
        }
    }

    /// <inheritdoc />
    [DataMember]
    public Guid? ContainerKey
    {
        get => _containerKey;
        set
        {
            SetPropertyValueAndDetectChanges(value, ref _containerKey, nameof(ContainerKey));
            if (value.HasValue)
            {
                SetPropertyValueAndDetectChanges(null, ref _parentId, ParentIdPropertyName);
            }
        }
    }

    /// <summary>
    ///     Gets or sets the Key for the Dictionary Item
    /// </summary>
    [DataMember]
    public string ItemKey
    {
        get => _itemKey;
        set => SetPropertyValueAndDetectChanges(value, ref _itemKey!, nameof(ItemKey));
    }

    /// <summary>
    ///     Gets or sets a list of translations for the Dictionary Item
    /// </summary>
    [DataMember]
    public IEnumerable<IDictionaryTranslation> Translations
    {
        get => _translations;
        set => SetPropertyValueAndDetectChanges(value, ref _translations!, nameof(Translations), DictionaryTranslationComparer);
    }

    /// <inheritdoc />
    [DataMember]
    public int CreatorId
    {
        get => _creatorId;
        set => SetPropertyValueAndDetectChanges(value, ref _creatorId, nameof(CreatorId));
    }

    /// <inheritdoc />
    [DataMember]
    public int Level
    {
        get => _level;
        set => SetPropertyValueAndDetectChanges(value, ref _level, nameof(Level));
    }

    /// <inheritdoc />
    [DataMember]
    public string Path
    {
        get => _path;
        set => SetPropertyValueAndDetectChanges(value, ref _path!, nameof(Path));
    }

    /// <inheritdoc />
    [DataMember]
    public int SortOrder
    {
        get => _sortOrder;
        set => SetPropertyValueAndDetectChanges(value, ref _sortOrder, nameof(SortOrder));
    }

    /// <inheritdoc />
    /// <remarks>
    ///     The name of a dictionary item is its <see cref="ItemKey" />.
    /// </remarks>
    string? ITreeEntity.Name
    {
        get => ItemKey;
        set
        {
            if (value is not null)
            {
                ItemKey = value;
            }
        }
    }

    /// <inheritdoc />
    /// <remarks>
    ///     The identifier of the tree parent: the root, a dictionary item container or a dictionary item.
    ///     It is not kept in sync with <see cref="ParentId" /> and <see cref="ContainerKey" /> by the model;
    ///     the repository resolves it from those keys when either of them has changed.
    /// </remarks>
    int ITreeEntity.ParentId
    {
        get
        {
            if (_hasTreeParentId)
            {
                return _treeParentId;
            }

            if (_treeParent is null)
            {
                throw new InvalidOperationException("Dictionary item does not have a parent.");
            }

            if (_treeParent.HasIdentity is false)
            {
                throw new InvalidOperationException("Dictionary item's parent does not have an identity.");
            }

            _treeParentId = _treeParent.Id;
            _hasTreeParentId = true;
            _treeParent = null;
            return _treeParentId;
        }

        set
        {
            if (value == 0)
            {
                throw new ArgumentException("Value cannot be zero.", nameof(value));
            }

            SetPropertyValueAndDetectChanges(value, ref _treeParentId, TreeParentIdPropertyName);
            _hasTreeParentId = true;
            _treeParent = null;
        }
    }

    /// <inheritdoc />
    bool ITreeEntity.Trashed => false;

    /// <inheritdoc />
    void ITreeEntity.SetParent(ITreeEntity? parent)
    {
        _hasTreeParentId = false;
        _treeParent = parent;
        OnPropertyChanged(TreeParentIdPropertyName);
    }
}
