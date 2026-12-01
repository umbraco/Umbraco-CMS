using Microsoft.Data.Sqlite;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Infrastructure.Persistence;

namespace Umbraco.Cms.Tests.Integration.Testing;

/// <summary>
/// Moves the test database to a file in WAL mode when the harness configures the connection.
/// </summary>
/// <remarks>
/// The harness's shared-cache in-memory SQLite database uses table locks rather than WAL snapshots, so it cannot
/// produce the conflicts that occur when another connection commits a write during a transaction. Umbraco creates
/// SQLite databases in WAL mode, so tests of those conflicts register this factory.
/// </remarks>
internal sealed class SqliteWalFileDatabaseFactory : IUmbracoDatabaseFactory
{
    private readonly IUmbracoDatabaseFactory _inner;
    private string? _filePath;

    public SqliteWalFileDatabaseFactory(IUmbracoDatabaseFactory inner) => _inner = inner;

    public bool Configured => _inner.Configured;

    public bool Initialized => _inner.Initialized;

    public string? ConnectionString => _inner.ConnectionString;

    public string? ProviderName => _inner.ProviderName;

    public bool CanConnect => _inner.CanConnect;

    public ISqlContext SqlContext => _inner.SqlContext;

    public IBulkSqlInsertProvider? BulkSqlInsertProvider => _inner.BulkSqlInsertProvider;

    public IUmbracoDatabase CreateDatabase() => _inner.CreateDatabase();

    public void ConfigureForUpgrade() => _inner.ConfigureForUpgrade();

    public void Configure(ConnectionStrings umbracoConnectionString)
    {
        // The harness configures the database before the fixture's own setup can ignore the test.
        if (Constants.ProviderNames.SQLLite.InvariantEquals(umbracoConnectionString.ProviderName) is false)
        {
            _inner.Configure(umbracoConnectionString);
            return;
        }

        _filePath = Path.Combine(Path.GetTempPath(), $"umbraco-{Guid.NewGuid():N}.sqlite.db");
        var fileConnectionString = new SqliteConnectionStringBuilder
        {
            DataSource = _filePath,
            ForeignKeys = true,
            Pooling = false,
        }.ConnectionString;

        using (var source = new SqliteConnection(umbracoConnectionString.ConnectionString))
        using (var destination = new SqliteConnection(fileConnectionString))
        {
            source.Open();
            destination.Open();
            source.BackupDatabase(destination);

            using SqliteCommand command = destination.CreateCommand();
            command.CommandText = "PRAGMA journal_mode = wal;";
            command.ExecuteNonQuery();
        }

        _inner.Configure(new ConnectionStrings
        {
            ConnectionString = fileConnectionString,
            ProviderName = umbracoConnectionString.ProviderName,
        });
    }

    public void Dispose()
    {
        _inner.Dispose();
        if (_filePath is null)
        {
            return;
        }

        SqliteConnection.ClearAllPools();
        foreach (var path in new[] { _filePath, _filePath + "-wal", _filePath + "-shm" })
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
            }
        }
    }
}
