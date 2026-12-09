// Copyright (c) Umbraco.
// See LICENSE for more details.

using System.Text.Json.Nodes;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Infrastructure.Migrations.Upgrade.V19_0_0;

/// <summary>
/// Shared harness for the min/max-to-range migration integration tests, adding readers for the migrated range.
/// </summary>
internal abstract class MigrateMinMaxToRangeTestBase : DataTypeMigrationTestBase
{
    protected static decimal? Min(JsonObject configuration, string rangeKey)
        => (configuration[rangeKey] as JsonObject)?["min"]?.GetValue<decimal>();

    protected static decimal? Max(JsonObject configuration, string rangeKey)
        => (configuration[rangeKey] as JsonObject)?["max"]?.GetValue<decimal>();
}
