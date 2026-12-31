# Umbraco.Cms.Api.Delivery

[← Repository root](../../CLAUDE.md)

Headless content delivery REST API for Umbraco CMS. Enables frontend applications to fetch published content, media, and member-protected resources.

**Type**: Class Library (NuGet Package)
**Target Framework**: .NET 10.0
**Purpose**: Content Delivery API for headless CMS scenarios

Shared API infrastructure (OpenAPI handlers, serialization, OpenIddict) lives in [Umbraco.Cms.Api.Common](../Umbraco.Cms.Api.Common/CLAUDE.md).

**This library exposes Umbraco content and media via REST for headless scenarios. Focus on query handlers, access control, and member authentication when working here.**

---

## Read Before Acting

| Before you... | Read or use |
|---|---|
| Add or change a selector, filter or sort handler, or the query service | [docs/querying.md](docs/querying.md) |
| Change access control, API keys, member authentication or protected content | [docs/security.md](docs/security.md) and [Api.Common: OpenIddict authentication](../Umbraco.Cms.Api.Common/docs/openiddict-authentication.md) |
| Change output caching, or anything a cached response varies by | [docs/output-caching.md](docs/output-caching.md) |
| Touch V1 code, output expansion, or `expand`/`fields` parsing | [docs/versioning.md](docs/versioning.md) |
| Add a controller, or change routing or JSON options | [docs/architecture.md](docs/architecture.md) |
| Change a public type, constructor, method or interface | [/docs/breaking-changes.md](../../docs/breaking-changes.md) |

---

## Testing

**Location**: No direct tests - tested via integration tests in test projects

```bash
dotnet test tests/Umbraco.Tests.Integration/ --filter "FullyQualifiedName~Delivery"
```

**Internals exposed to** (csproj lines 28-36):
- `Umbraco.Tests.UnitTests`
- `Umbraco.Tests.Integration`
- `DynamicProxyGenAssembly2` (for mocking)

**Focus areas**:
- Query parsing (selectors, filters, sorts)
- Member authentication flows
- Output caching behavior
- Protected content access

---

## Configuration (appsettings.json)

```json
{
  "Umbraco": {
    "CMS": {
      "DeliveryApi": {
        "Enabled": true,
        "PublicAccess": true,
        "ApiKey": "your-api-key",
        "Media": {
          "Enabled": true,
          "PublicAccess": true
        },
        "MemberAuthorization": {
          "AuthorizationCodeFlow": { "Enabled": true },
          "ClientCredentialsFlow": { "Enabled": false }
        },
        "OutputCache": {
          "Enabled": true,
          "ContentDuration": "00:01:00",
          "MediaDuration": "00:01:00"
        }
      }
    }
  }
}
```

## API Endpoints Summary

**Content** (`/umbraco/delivery/api/v2/content`):
- `GET /item/{id}` - Single content by GUID
- `GET /item/{path}` - Single content by route
- `GET /items` - Multiple by IDs
- `GET /` - Query with fetch/filter/sort

**Media** (`/umbraco/delivery/api/v2/media`):
- `GET /item/{id}` - Single media by GUID
- `GET /item/{path}` - Single media by path
- `GET /items` - Multiple by IDs
- `GET /` - Query media

**Security** (`/umbraco/delivery/api/v1/security/member`):
- `GET /authorize` - Start OAuth flow
- `POST /token` - Exchange code for token
- `GET /signout` - Revoke session

## Key Classes

| Class | Purpose | File |
|-------|---------|------|
| `DeliveryApiControllerBase` | Base controller with path decoding | Controllers/DeliveryApiControllerBase.cs |
| `ApiContentQueryService` | Query orchestration | Services/ApiContentQueryService.cs |
| `ApiAccessService` | Access control logic | Services/ApiAccessService.cs |
| `DeliveryApiOutputCachePolicy` | Cache policy implementation | Caching/DeliveryApiOutputCachePolicy.cs |
| `MemberController` | OAuth endpoints | Controllers/Security/MemberController.cs |
| `RequestContextOutputExpansionStrategyV2` | V2 output expansion | Rendering/RequestContextOutputExpansionStrategyV2.cs |

## Important Files

- `Umbraco.Cms.Api.Delivery.csproj` - Project dependencies
- `DependencyInjection/UmbracoBuilderExtensions.cs` - DI registration (lines 33-141)
- `Configuration/DeliveryApiConfiguration.cs` - API constants
- `Services/ApiContentQueryService.cs` - Query execution

---

## Docs

| Doc | Covers |
|---|---|
| [docs/architecture.md](docs/architecture.md) | Technologies, project structure, design patterns, path decoding workaround, JSON options, obsolete-reference warnings |
| [docs/querying.md](docs/querying.md) | Selectors, filters and sorts, empty results, start item fallback, Examine |
| [docs/security.md](docs/security.md) | Public, API key and preview access, member OAuth flows, protected content, token revocation |
| [docs/output-caching.md](docs/output-caching.md) | Cache policies, when output caching is disabled, vary-by headers |
| [docs/versioning.md](docs/versioning.md) | V1 and V2 differences, pending V1 removal |

## Getting Help

- **Official docs**: https://docs.umbraco.com/umbraco-cms/reference/content-delivery-api
- **Media docs**: https://docs.umbraco.com/umbraco-cms/reference/content-delivery-api/media-delivery-api
