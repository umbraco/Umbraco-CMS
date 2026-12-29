using System.Data.Common;
using System.Reflection;
using Microsoft.Data.SqlClient;
using NUnit.Framework;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Persistence.SqlServer.Services;

namespace Umbraco.Cms.Tests.UnitTests.Umbraco.Cms.Persistence.SqlServer;

[TestFixture]
public class SqlConnectionFailureTests
{
    private const int CertificateNotTrustedError = -2146893019;

    [TestCase(4060, ExpectedResult = InstallOperationStatus.DatabaseNotAccessible)]
    [TestCase(18456, ExpectedResult = InstallOperationStatus.DatabaseLoginFailed)]
    [TestCase(CertificateNotTrustedError, ExpectedResult = InstallOperationStatus.DatabaseConnectionFailed)]
    public InstallOperationStatus GetStatus_When_Server_Was_Reached_Returns_Status_For_Error_Number(int errorNumber)
        => SqlConnectionFailure.GetStatus(CreateSqlException(errorNumber, Guid.NewGuid()));

    [TestCase(258)]
    [TestCase(11001)]
    public void GetStatus_When_Server_Was_Not_Reached_Returns_DatabaseServerUnreachable(int errorNumber)
    {
        InstallOperationStatus status = SqlConnectionFailure.GetStatus(CreateSqlException(errorNumber, Guid.Empty));

        Assert.That(status, Is.EqualTo(InstallOperationStatus.DatabaseServerUnreachable));
    }

    [Test]
    public void GetStatus_When_Not_SqlException_Returns_DatabaseConnectionFailed()
    {
        InstallOperationStatus status = SqlConnectionFailure.GetStatus(new OtherDbException());

        Assert.That(status, Is.EqualTo(InstallOperationStatus.DatabaseConnectionFailed));
    }

    [Test]
    public void SqlServer_Provider_Returns_Specific_Status()
        => AssertReturnsLoginFailed(new SqlServerDatabaseProviderMetadata());

    [Test]
    public void SqlAzure_Provider_Returns_Specific_Status()
        => AssertReturnsLoginFailed(new SqlAzureDatabaseProviderMetadata());

    private static void AssertReturnsLoginFailed(IDatabaseProviderMetadata provider)
    {
        InstallOperationStatus status = provider.GetConnectionFailureStatus(CreateSqlException(18456, Guid.NewGuid()));

        Assert.That(status, Is.EqualTo(InstallOperationStatus.DatabaseLoginFailed));
    }

    // SqlException has no public constructor, so it has to be created through reflection.
    private static SqlException CreateSqlException(int errorNumber, Guid connectionId)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

        ConstructorInfo errorConstructor = typeof(SqlError).GetConstructor(
            flags,
            [typeof(int), typeof(byte), typeof(byte), typeof(string), typeof(string), typeof(string), typeof(int), typeof(Exception)])!;
        var error = errorConstructor.Invoke([errorNumber, (byte)0, (byte)11, "server", "message", string.Empty, 0, null]);

        var errors = (SqlErrorCollection)typeof(SqlErrorCollection).GetConstructor(flags, Type.EmptyTypes)!.Invoke(null);
        typeof(SqlErrorCollection).GetMethod("Add", flags, [typeof(SqlError)])!.Invoke(errors, [error]);

        ConstructorInfo exceptionConstructor = typeof(SqlException).GetConstructor(
            flags,
            [typeof(string), typeof(SqlErrorCollection), typeof(Exception), typeof(Guid)])!;
        return (SqlException)exceptionConstructor.Invoke(["message", errors, null, connectionId]);
    }

    private sealed class OtherDbException : DbException
    {
    }
}
