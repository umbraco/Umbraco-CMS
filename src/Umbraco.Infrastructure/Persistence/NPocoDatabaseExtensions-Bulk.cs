using NPoco;
using Umbraco.Cms.Infrastructure.Persistence;

namespace Umbraco.Extensions;

/// <summary>
///     Provides extension methods to NPoco Database class.
/// </summary>
public static partial class NPocoDatabaseExtensions
{
    /// <summary>
    ///     The largest number of rows <see cref="InsertRows{T}"/> inserts with individual statements.
    /// </summary>
    internal const int MaxRowsForIndividualInserts = 100;

    /// <summary>
    ///     Inserts records with one statement per record when there are only a few, and with a bulk insert otherwise.
    /// </summary>
    /// <typeparam name="T">The type of the records.</typeparam>
    /// <param name="database">The database.</param>
    /// <param name="records">The records to insert.</param>
    /// <remarks>
    ///     A bulk insert validates foreign keys with a plan estimated for many rows, which on SQL Server scans the
    ///     referenced index and so waits for uncommitted changes to rows the insert does not reference. An individual
    ///     insert validates its key with a seek. Use this for writes that run inside another transaction, where such a
    ///     wait would be held under that transaction's locks.
    /// </remarks>
    internal static void InsertRows<T>(this IUmbracoDatabase database, IReadOnlyCollection<T> records)
    {
        if (records.Count == 0)
        {
            return;
        }

        if (records.Count > MaxRowsForIndividualInserts)
        {
            database.InsertBulk(records);
            return;
        }

        foreach (T record in records)
        {
            database.Insert(record);
        }
    }

    /// <summary>
    ///     Determines whether a column should be part of a bulk-insert.
    /// </summary>
    /// <param name="pocoData">The PocoData object corresponding to the record's type.</param>
    /// <param name="column">The column.</param>
    /// <returns>A value indicating whether the column should be part of the bulk-insert.</returns>
    /// <remarks>Columns that are primary keys and auto-incremental, or result columns, are excluded from bulk-inserts.</remarks>
    public static bool IncludeColumn(PocoData pocoData, KeyValuePair<string, PocoColumn> column) =>
        column.Value.ResultColumn == false
        && (pocoData.TableInfo.AutoIncrement == false || column.Key != pocoData.TableInfo.PrimaryKey);
}
