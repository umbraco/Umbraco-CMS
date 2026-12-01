# Testing

[← Repository root](../CLAUDE.md)

How to run the test projects. The rules for writing tests are in the [root CLAUDE.md](../CLAUDE.md#testing-practices); harness pitfalls for integration tests are in [tests/Umbraco.Tests.Integration/CLAUDE.md](../tests/Umbraco.Tests.Integration/CLAUDE.md).

## Test Naming (C#)

- Test classes are postfixed with `Tests` (e.g., `OrderServiceTests`), one test class per class under test.
- Test methods use the `Can_`/`Cannot_` pattern with PascalCase underscore-separated words: `Can_Schedule_Publish_Invariant`, `Cannot_Delete_Non_Existing`.
- Large test classes are split into partial files by method: `ContentServiceTests.Delete.cs`, `ContentServiceTests.Publish.cs`.

Backoffice (TypeScript) test naming is in [Backoffice: testing](../src/Umbraco.Web.UI.Client/docs/testing.md#test-naming-convention).

## Running Tests

```bash
# Run all tests
dotnet test

# Run specific test category
dotnet test --filter "Category=Integration"
```

## Integration Test Database Configuration

Integration tests are configured in `tests/Umbraco.Tests.Integration/appsettings.Tests.json`.

The `Tests:Database:DatabaseType` setting controls which database is used:
- `"SQLite"` (default) - No external dependencies
- `"LocalDb"` - Uses SQL Server LocalDB, required for SQL Server-specific tests (e.g., page-level locking, `sys.dm_tran_locks`)

SQL Server-specific tests use `BaseTestDatabase.IsSqlite()` to skip when running on SQLite.
