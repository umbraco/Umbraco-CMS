using System.Data.Common;
using Microsoft.Data.SqlClient;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace Umbraco.Cms.Persistence.SqlServer.Services;

/// <summary>
///     Determines why a connection to a SQL Server or Azure SQL database failed.
/// </summary>
internal static class SqlConnectionFailure
{
    private const int CannotOpenDatabaseError = 4060;

    private const int LoginFailedError = 18456;

    /// <summary>
    ///     Gets the status describing why the connection failed.
    /// </summary>
    /// <param name="exception">The exception thrown while connecting to the database.</param>
    /// <returns>The status describing the failure, or <see cref="InstallOperationStatus.DatabaseConnectionFailed" /> if the reason is unknown.</returns>
    public static InstallOperationStatus GetStatus(DbException exception)
    {
        if (exception is SqlException sqlException)
        {
            // The connection ID is only assigned once the server has been reached.
            if (sqlException.ClientConnectionId == Guid.Empty)
            {
                return InstallOperationStatus.DatabaseServerUnreachable;
            }

            switch (sqlException.Number)
            {
                case CannotOpenDatabaseError:
                    return InstallOperationStatus.DatabaseNotAccessible;
                case LoginFailedError:
                    return InstallOperationStatus.DatabaseLoginFailed;
                default:
                    return InstallOperationStatus.DatabaseConnectionFailed;
            }
        }

        return InstallOperationStatus.DatabaseConnectionFailed;
    }
}
