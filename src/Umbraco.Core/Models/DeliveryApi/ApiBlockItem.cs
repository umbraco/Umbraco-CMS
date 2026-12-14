using System.Text.Json.Serialization;

namespace Umbraco.Cms.Core.Models.DeliveryApi;

/// <summary>
///     Represents a block item in the Delivery API.
/// </summary>
public class ApiBlockItem
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ApiBlockItem" /> class.
    /// </summary>
    /// <param name="content">The content element of the block.</param>
    /// <param name="settings">The optional settings element of the block.</param>
    public ApiBlockItem(IApiElement content, IApiElement? settings)
        : this(content, settings, null)
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="ApiBlockItem" /> class.
    /// </summary>
    /// <param name="content">The content element of the block.</param>
    /// <param name="settings">The optional settings element of the block.</param>
    /// <param name="id">The optional layout key identifying this block placement.</param>
    public ApiBlockItem(IApiElement content, IApiElement? settings, Guid? id)
    {
        Content = content;
        Settings = settings;
        Id = id;
    }

    /// <summary>
    ///     Gets the optional layout key identifying this block placement.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? Id { get; }

    /// <summary>
    ///     Gets the content element of the block.
    /// </summary>
    public IApiElement Content { get; }

    /// <summary>
    ///     Gets the optional settings element of the block.
    /// </summary>
    public IApiElement? Settings { get; }
}
