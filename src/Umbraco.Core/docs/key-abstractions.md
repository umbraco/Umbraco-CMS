# Key Abstractions, Constants and Configuration

[← Umbraco.Core](../CLAUDE.md)

The interfaces, base classes, constants and settings types that most Core work touches.

## Important Base Classes and Interfaces

### Service Layer
- `IContentService` - Content CRUD operations
- `IContentTypeService` - Content type management
- `IMediaService` - Media operations
- `IDataTypeService` - Data type configuration
- `IUserService` - User management
- `ILanguageService` - Languages
- `IDictionaryItemService` - Dictionary items
- `IRelationService` - Entity relationships

### Content Models
- `IContent` / `IContentBase` - Document entities
- `IContentType` - Document type definition
- `IProperty` / `IPropertyType` - Property definitions
- `IPublishedContent` - Read-only published content

### Infrastructure
- `ICoreScopeProvider` - Unit of work / transactions
- `IEventAggregator` - Notification publishing
- `IUmbracoMapper` - Object mapping
- `IComposer` / `IUmbracoBuilder` - DI registration

### Entity Base Classes
- `EntityBase` - Basic entity with Id, Key, dates
- `TreeEntityBase` - Adds Name, hierarchy
- `BeingDirty` / `ICanBeDirty` - Change tracking

## Key Files and Constants

1. **Constants.cs** (and 40 Constants-*.cs files)
   - `Constants.System.*` - System-level constants
   - `Constants.Security.*` - Security and authorization
   - `Constants.Conventions.*` - Naming conventions
   - `Constants.PropertyEditors.*` - Built-in property editor aliases
   - `Constants.ObjectTypes.*` - Entity type GUIDs
   - Use these instead of magic strings!

2. **Udi.cs** / **GuidUdi.cs** / **StringUdi.cs**
   - Umbraco Identifiers (like URIs): `umb://document/{guid}`
   - Used throughout for entity references
   - `UdiParser.Parse("umb://document/...")` to parse

3. **Attempt.cs** and **Attempt<TResult, TStatus>.cs**
   - Result pattern for operations that can fail
   - `Attempt.Succeed(value)` / `Attempt.Fail<T>()`
   - `Attempt<Content, ContentEditingOperationStatus>` - typed result with status

> Writing or reviewing a query with a `WHERE IN` on a runtime-sized collection? See [Infrastructure: the SQL Server 2100-parameter limit](../../Umbraco.Infrastructure/docs/sql-parameter-limit.md) — that's where the full helper list (`Constants.Sql.MaxParameterCount`, `InGroupsOf`, NPoco's `FetchByGroups`) and the decision rules live.

## Configuration

Configuration models in `/Configuration/Models`:
- `ContentSettings` - Content-related settings
- `GlobalSettings` - Global Umbraco settings
- `SecuritySettings` - Security configuration
- `DeliveryApiSettings` - Delivery API configuration
- Access via `IOptionsMonitor<TSettings>`

### Only top-level settings are bound as options

**Only top-level settings are bound as options.** A settings class is bound to configuration *only* when it has an explicit `AddUmbracoOptions<T>()` registration in `UmbracoBuilder.Configuration.cs` (the `[UmbracoOptions]` attribute alone does nothing — nothing scans for it). A **nested** settings class exposed as a property of another settings class (e.g. `ContentSettings.Imaging`, `SecuritySettings.UserPassword`) is populated as part of binding its parent — it is *not* independently bound. Do **not** inject a nested settings type directly as `IOptions<TNested>`/`IOptionsSnapshot<TNested>`: with no registration the options system silently hands back a **default-constructed** instance and all user configuration is ignored. Instead inject the parent and read the nested property (`_contentSettings.Imaging`). The `UserPassword`/`MemberPassword` settings that *are* separately registered are a legacy exception slated for removal (see the `TODO (V18)` in `UmbracoBuilder.Configuration.cs`); don't copy that pattern for new nested settings.
