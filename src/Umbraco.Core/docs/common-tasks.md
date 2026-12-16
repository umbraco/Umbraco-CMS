# Common Development Tasks

[← Umbraco.Core](../CLAUDE.md)

Worked examples for the changes most often made against Core contracts. The patterns behind them are in [patterns.md](patterns.md).

## Creating a New Service

```csharp
// 1. Define interface in Umbraco.Core/Services/IMyService.cs
public interface IMyService
{
    Task<Attempt<MyResult, MyOperationStatus>> CreateAsync(...);
}

// 2. Define operation status in Services/OperationStatus/
public enum MyOperationStatus
{
    Success,
    NotFound,
    ValidationFailed
}

// 3. Implement in Umbraco.Core/Services/ (or Umbraco.Infrastructure if it needs Infrastructure concerns)
// 4. Register in a Composer
builder.Services.AddScoped<IMyService, MyService>();
```

## Adding a Notification Handler

```csharp
// 1. Identify notification (e.g., ContentSavingNotification)
// 2. Create handler
public class MyContentHandler : INotificationHandler<ContentSavingNotification>
{
    public void Handle(ContentSavingNotification notification)
    {
        foreach (var content in notification.SavedEntities)
        {
            // Validate, modify, or react
        }

        // Cancel if needed (for cancellable notifications)
        // notification.Cancel = true;
    }
}

// 3. Register in Composer
builder.AddNotificationHandler<ContentSavingNotification, MyContentHandler>();
```

If the handler does durable work, read [Durable handlers vs. distributed-cache-only publishers](patterns.md#durable-handlers-vs-distributed-cache-only-publishers) first.

## Creating a Property Editor

```csharp
// 1. Define in Umbraco.Core/PropertyEditors/
[DataEditor("My.Alias", "My Editor", "view")]
public class MyPropertyEditor : DataEditor
{
    public MyPropertyEditor(IDataValueEditorFactory dataValueEditorFactory)
        : base(dataValueEditorFactory)
    { }

    protected override IDataValueEditor CreateValueEditor()
    {
        return DataValueEditorFactory.Create<MyValueEditor>(Attribute!);
    }
}

// 2. Register in Composer
builder.PropertyEditors().Add<MyPropertyEditor>();
```

## Working with Content

```csharp
public class MyService
{
    private readonly IContentService _contentService;
    private readonly ICoreScopeProvider _scopeProvider;

    public async Task UpdateContentAsync(Guid key)
    {
        await using ICoreScope scope = _scopeProvider.CreateCoreScope();

        IContent? content = await _contentService.GetByIdAsync(key, CancellationToken.None);
        if (content == null)
            return;

        // Modify content
        content.SetValue("propertyAlias", "new value");

        // Save (triggers notifications)
        Attempt<ContentSaveOperationStatus> result =
            await _contentService.SaveAsync(content, Constants.Security.SuperUserKey, null, CancellationToken.None);

        scope.Complete();
    }
}
```

## Extending Content Types

```csharp
public class ContentTypeCustomizationComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.AddNotificationHandler<ContentTypeSavedNotification, MyHandler>();
    }
}

public class MyHandler : INotificationHandler<ContentTypeSavedNotification>
{
    public void Handle(ContentTypeSavedNotification notification)
    {
        foreach (var contentType in notification.SavedEntities)
        {
            // React to content type changes
        }
    }
}
```

## Defining Configuration

```csharp
// 1. Create settings class in Configuration/Models/
public class MySettings
{
    public string ApiKey { get; set; } = string.Empty;
    public int MaxItems { get; set; } = 10;
}

// 2. Bind in Composer
builder.Services.Configure<MySettings>(
    builder.Config.GetSection("Umbraco:MySettings"));

// 3. Inject via IOptionsMonitor<MySettings>
```

Nested settings classes are not bound on their own — see [Only top-level settings are bound as options](key-abstractions.md#only-top-level-settings-are-bound-as-options).
