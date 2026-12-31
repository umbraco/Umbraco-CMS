// Copyright (c) Umbraco.
// See LICENSE for more details.

using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Models.Blocks;

namespace Umbraco.Cms.Core.PropertyEditors;

/// <summary>
/// A handler for Single block editors used to bind to notifications
/// </summary>
public class SingleBlockPropertyNotificationHandler : BlockEditorPropertyNotificationHandlerBase<SingleBlockLayoutItem>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SingleBlockPropertyNotificationHandler"/> class.
    /// </summary>
    /// <param name="logger">An <see cref="ILogger{SingleBlockPropertyNotificationHandler}"/> used for logging within the handler.</param>
    public SingleBlockPropertyNotificationHandler(ILogger<SingleBlockPropertyNotificationHandler> logger)
        : base(logger)
    {
    }

    /// <inheritdoc />
    protected override string EditorAlias => Constants.PropertyEditors.Aliases.SingleBlock;
}
