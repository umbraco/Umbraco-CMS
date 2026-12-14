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
    /// <param name="id">The optional key that identifies this placement of the block.</param>
    [JsonConstructor]
    public ApiBlockItem(IApiElement content, IApiElement? settings, Guid? id = null)
    {
        Content = content;
        Settings = settings;
        Id = id;
    }

    /// <summary>
    ///     Gets the optional key that identifies this placement of the block.
    /// </summary>
    /// <remarks>
    ///     Distinguishes placements that share the same content element. Rich text markup refers to it from each
    ///     block tag (<c>data-block-id</c>, or <c>block-id</c> in the JSON element output).
    /// </remarks>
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
