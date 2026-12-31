# Build and Test

[← Umbraco.Infrastructure](../CLAUDE.md)

Project-scoped commands, where the tests live, and what to check before opening a PR. Solution-wide commands are in [/docs/build-and-ci.md](../../../docs/build-and-ci.md#essential-commands) and [/docs/testing.md](../../../docs/testing.md).

## Commands

```bash
# Build
dotnet build src/Umbraco.Infrastructure

# Test (tests in ../../tests/)
dotnet test --filter "FullyQualifiedName~Infrastructure"

# Format code
dotnet format src/Umbraco.Infrastructure

# Build with all warnings (note: many suppressed, see .csproj:31)
dotnet build src/Umbraco.Infrastructure /p:TreatWarningsAsErrors=true

# Pack
dotnet pack src/Umbraco.Infrastructure -c Release
```

The suppressed warnings are listed under [Technical Debt](architecture.md#technical-debt).

## Environment Setup
1. **Prerequisites**: .NET 10 SDK, SQL Server or SQLite
2. **IDE**: Visual Studio 2022, Rider, or VS Code
3. **Database**: Automatically created on first run (see Install/DatabaseSchemaCreator.cs)

## Test Location
- **Unit Tests**: `tests/Umbraco.Tests.UnitTests/Umbraco.Infrastructure/`
- **Integration Tests**: `tests/Umbraco.Tests.Integration/Umbraco.Infrastructure/`
- **Benchmarks**: `tests/Umbraco.Tests.Benchmarks/`

## Running Tests
```bash
# All Infrastructure tests
dotnet test --filter "FullyQualifiedName~Infrastructure"

# Specific area (e.g., Persistence)
dotnet test --filter "FullyQualifiedName~Infrastructure.Persistence"

# Integration tests only
dotnet test --filter "Category=Integration&FullyQualifiedName~Infrastructure"
```

## Testing Focus
1. **Repository tests** - CRUD operations, query translation
2. **Scope tests** - Transaction behavior, nested scopes
3. **Migration tests** - Schema creation, upgrade paths
4. **Service tests** - Business logic, notification firing
5. **Mapper tests** - DTO ↔ Entity conversion accuracy

## InternalsVisibleTo
Tests have access to internal types (see .csproj:73-93):
- `Umbraco.Tests`, `Umbraco.Tests.UnitTests`, `Umbraco.Tests.Integration`, `Umbraco.Tests.Common`, `Umbraco.Tests.Benchmarks`
- `DynamicProxyGenAssembly2` (for Moq)

## Quality Gates Before PR
1. All tests pass
2. Code formatted (`dotnet format`)
3. No new warnings (check suppressed warnings list in .csproj:31)
4. Database migrations tested (upgrade from previous version)
5. Scope usage correct (all scopes completed)
