# Known Issues

[← Umbraco.Cms.Api.Management](../CLAUDE.md)

## Domain-Specific Edge Cases

**Document Operations**:
1. **Publishing with descendants** - Can timeout on large trees
   - Use `PublishDocumentWithDescendantsController` with result polling
   - See `Controllers/Document/PublishDocumentWithDescendantsResultController.cs`

2. **Recycle bin operations** - Items in recycle bin can't be published
   - Check `IsTrashed` before publish operations

3. **Public access rules** - Affects authorization and routing
   - See `Controllers/Document/CreatePublicAccessDocumentController.cs`

**Media Upload**:
1. **Large file uploads** - Request size limits in parent app
   - Controllers accept multipart/form-data
   - Temporary files cleaned by background job

2. **Media picker** - Can reference deleted media
   - Validation in `Factories/` checks for orphaned references

**User Management**:
1. **External logins** - Auto-linking can create duplicate users if email mismatches
   - See `Security/ExternalSignInAutoLinkOptions.cs`

2. **User groups** - Deleting user group doesn't delete users
   - Users reassigned to default group

**Webhooks**:
1. **Webhook failures** - Failed webhooks retry with exponential backoff
   - See `Controllers/Webhook/` for configuration

## Known Gotchas (from TODO comments)

**StyleSheet/Script/PartialView Tree Controllers** - All have identical TODO comment:
```
TODO: [NL] This must return path segments for a query to work
// src/Umbraco.Cms.Api.Management/Controllers/Stylesheet/Tree/StylesheetTreeControllerBase.cs
// src/Umbraco.Cms.Api.Management/Controllers/Script/Tree/ScriptTreeControllerBase.cs
// src/Umbraco.Cms.Api.Management/Controllers/PartialView/Tree/PartialViewTreeControllerBase.cs
```

**BackOfficeController** - External login TODO:
```
// src/Umbraco.Cms.Api.Management/Controllers/Security/BackOfficeController.cs
// TODO: Handle external logins properly
```

## Code Smells to Watch For

1. **Large factory classes** - Some factories have 1000+ lines (e.g., `UserGroupPresentationFactory.cs`)
   - Consider splitting by operation

2. **Repeated authorization checks** - Each controller duplicates auth logic
   - Already abstracted to base classes, but still verbose

3. **ViewModel explosion** - 1000+ ViewModel classes across ViewModels/ folders
   - Consider shared base models or composition

## Technical Debt

Top issues from TODO comments:

1. **Warnings Suppressed** (Umbraco.Cms.Api.Management.csproj:9-22):
   ```
   TODO: Fix and remove overrides:
   - SA1117: params all on same line
   - SA1401: make fields private
   - SA1134: own line attributes
   - CS0108: hidden inherited member
   - CS0618/CS9042: update obsolete references
   - CS1998: remove async or make method synchronous
   - CS8524: switch statement exhaustiveness
   - IDE0060: removed unused parameter
   - SA1649: file name match type
   - CS0419: ambiguous reference
   - CS1573: param tag for all parameters
   - CS1574: unresolveable cref
   ```

2. **Tree Controller Path Segments** (multiple files):
   - Stylesheet/Script/PartialView tree controllers need path segment support for queries
   - Files: `Controllers/Stylesheet/Tree/StylesheetTreeControllerBase.cs`
   - Files: `Controllers/Script/Tree/ScriptTreeControllerBase.cs`
   - Files: `Controllers/PartialView/Tree/PartialViewTreeControllerBase.cs`

3. **External Login Handling** (Controllers/Security/BackOfficeController.cs):
   - TODO: Handle external logins properly

4. **Large Factory Classes** (Factories/UserGroupPresentationFactory.cs):
   - Some factories exceed 1000 lines - consider splitting

5. **ViewModel Explosion** - 1000+ ViewModel classes
   - Consider shared base models or composition to reduce duplication
