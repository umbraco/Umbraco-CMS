using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Tests.Common.Builders;
using Umbraco.Cms.Tests.Common.Builders.Extensions;
using Umbraco.Cms.Tests.Common.Testing;
using Umbraco.Cms.Tests.Integration.Testing;

namespace Umbraco.Cms.Tests.Integration.Umbraco.Core.Services;

/// <summary>
/// Verifies that user and user group writes succeed when another connection commits a write after they have read
/// and before they write.
/// </summary>
/// <remarks>
/// The harness's shared-cache in-memory SQLite database uses table locks rather than WAL snapshots, so it cannot
/// produce the conflict these tests are about. The fixture copies the test database to a file in WAL mode - the way
/// Umbraco creates SQLite databases - and runs against that. The concurrent write is committed from the saving
/// notification, which every write under test publishes after it has read and before it writes. Where a write
/// doesn't read before publishing it, the fixture reads from the notification first, as a handler may.
/// </remarks>
[TestFixture]
[UmbracoTest(Database = UmbracoTestOptions.Database.NewSchemaPerTest, Logger = UmbracoTestOptions.Logger.Mock)]
internal sealed class UserAndUserGroupConcurrentWriteTests : UmbracoIntegrationTest
{
    private static readonly ConcurrentWriter _concurrentWriter = new();

    private IUserGroupService UserGroupService => GetRequiredService<IUserGroupService>();

    private IUserService UserService => GetRequiredService<IUserService>();

    private IKeyValueService KeyValueService => GetRequiredService<IKeyValueService>();

    private IUserStore<BackOfficeIdentityUser> BackOfficeUserStore => GetRequiredService<IUserStore<BackOfficeIdentityUser>>();

    [SetUp]
    public void SkipUnlessSqlite()
    {
        if (BaseTestDatabase.IsSqlite() is false)
        {
            Assert.Ignore("The conflict under test is specific to SQLite's WAL snapshot isolation.");
        }

        _concurrentWriter.KeyValueService = KeyValueService;
    }

    [TearDown]
    public void ResetConcurrentWriter() => _concurrentWriter.Reset();

    protected override void CustomTestSetup(IUmbracoBuilder builder)
    {
        builder.Services.AddSingleton(_concurrentWriter);

        builder.Services.AddUnique<IUmbracoDatabaseFactory>(services =>
            new WalFileDatabaseFactory(services.GetRequiredService<TestUmbracoDatabaseFactoryProvider>().Create()));

        builder.Services.AddUnique<IUserInviteSender, NoOpUserInviteSender>();
        builder.Services.AddUnique<IInviteUriProvider, TestInviteUriProvider>();

        builder
            .AddNotificationHandler<UserGroupSavingNotification, ConcurrentWriteOnSavingHandler>()
            .AddNotificationHandler<UserSavingNotification, ConcurrentWriteOnSavingHandler>();
    }

    [Test]
    public async Task Creating_A_User_Group_Succeeds_When_Another_Connection_Commits_A_Write_While_It_Runs()
    {
        IUserGroup userGroup = new UserGroupBuilder()
            .WithAlias("concurrentWriteTest")
            .WithName("Concurrent Write Test")
            .Build();

        _concurrentWriter.Arm();
        var result = await UserGroupService.CreateAsync(userGroup, Constants.Security.SuperUserKey);

        Assert.IsTrue(result.Success, $"Creating the user group failed with status {result.Status}.");
        await AssertConcurrentWriteCommitted();
        Assert.IsNotNull(await UserGroupService.GetAsync("concurrentWriteTest"));
    }

    [Test]
    public async Task Updating_A_User_Group_Succeeds_When_Another_Connection_Commits_A_Write_While_It_Runs()
    {
        IUserGroup userGroup = (await UserGroupService.GetAsync(Constants.Security.EditorGroupKey))!;
        userGroup.Description = "Updated while another connection writes";

        _concurrentWriter.Arm();
        var result = await UserGroupService.UpdateAsync(userGroup, Constants.Security.SuperUserKey);

        Assert.IsTrue(result.Success, $"Updating the user group failed with status {result.Status}.");
        await AssertConcurrentWriteCommitted();
        Assert.AreEqual(
            "Updated while another connection writes",
            (await UserGroupService.GetAsync(Constants.Security.EditorGroupKey))!.Description);
    }

    [Test]
    public async Task Updating_A_User_Succeeds_When_Another_Connection_Commits_A_Write_While_It_Runs()
    {
        var userGroupKeys = new HashSet<Guid> { Constants.Security.EditorGroupKey };
        var createResult = await UserService.CreateAsync(
            Constants.Security.SuperUserKey,
            new UserCreateModel
            {
                Email = "concurrent@test.com",
                UserName = "concurrent@test.com",
                Name = "Concurrent Write Test",
                UserGroupKeys = userGroupKeys,
            },
            true);
        Assert.IsTrue(createResult.Success, $"Creating the user failed with status {createResult.Status}.");
        IUser user = createResult.Result.CreatedUser!;

        var model = new UserUpdateModel
        {
            ExistingUserKey = user.Key,
            Email = user.Email,
            UserName = user.Username,
            Name = "Renamed while another connection writes",
            LanguageIsoCode = user.Language!,
            ContentStartNodeKeys = new HashSet<Guid>(),
            MediaStartNodeKeys = new HashSet<Guid>(),
            UserGroupKeys = userGroupKeys,
        };

        _concurrentWriter.Arm();
        var result = await UserService.UpdateAsync(Constants.Security.SuperUserKey, model);

        Assert.IsTrue(result.Success, $"Updating the user failed with status {result.Status}.");
        await AssertConcurrentWriteCommitted();
        Assert.AreEqual("Renamed while another connection writes", (await UserService.GetAsync(user.Key))!.Name);
    }

    [Test]
    public async Task Updating_A_Back_Office_Identity_User_Succeeds_When_Another_Connection_Commits_A_Write_While_It_Runs()
    {
        var userId = Constants.Security.SuperUserIdAsString;
        BackOfficeIdentityUser identityUser = (await BackOfficeUserStore.FindByIdAsync(userId, CancellationToken.None))!;
        var lastLoginDate = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
        identityUser.LastLoginDate = lastLoginDate;

        _concurrentWriter.Arm();
        IdentityResult result = await BackOfficeUserStore.UpdateAsync(identityUser, CancellationToken.None);

        Assert.IsTrue(result.Succeeded);
        await AssertConcurrentWriteCommitted();
        Assert.AreEqual(lastLoginDate, (await UserService.GetAsync(Constants.Security.SuperUserKey))!.LastLoginDate);
    }

    [Test]
    public async Task Saving_A_User_Succeeds_When_A_Saving_Handler_Reads_And_Another_Connection_Commits_A_Write()
    {
        IUser user = (await UserService.GetAsync(Constants.Security.SuperUserKey))!;
        user.Name = "Saved while another connection writes";

        _concurrentWriter.Arm(readFirst: true);
        UserService.Save(user);

        await AssertConcurrentWriteCommitted();
        Assert.AreEqual("Saved while another connection writes", (await UserService.GetAsync(user.Key))!.Name);
    }

    [Test]
    public async Task Inviting_A_User_Succeeds_When_Another_Connection_Commits_A_Write_While_It_Runs()
    {
        _concurrentWriter.Arm();
        var result = await UserService.InviteAsync(Constants.Security.SuperUserKey, CreateInviteModel());

        Assert.IsTrue(result.Success, $"Inviting the user failed with status {result.Status}.");
        await AssertConcurrentWriteCommitted();
        Assert.IsNotNull(UserService.GetByEmail("invited@test.com"));
    }

    [Test]
    public async Task Resending_An_Invitation_Succeeds_When_Another_Connection_Commits_A_Write_While_It_Runs()
    {
        var inviteResult = await UserService.InviteAsync(Constants.Security.SuperUserKey, CreateInviteModel());
        Assert.IsTrue(inviteResult.Success, $"Inviting the user failed with status {inviteResult.Status}.");
        IUser invitedUser = inviteResult.Result.InvitedUser!;

        _concurrentWriter.Arm();
        var result = await UserService.ResendInvitationAsync(
            Constants.Security.SuperUserKey,
            new UserResendInviteModel { InvitedUserKey = invitedUser.Key });

        Assert.IsTrue(result.Success, $"Resending the invitation failed with status {result.Status}.");
        await AssertConcurrentWriteCommitted();
    }

    private static UserInviteModel CreateInviteModel() => new()
    {
        Email = "invited@test.com",
        UserName = "invited@test.com",
        Name = "Concurrent Write Invite",
        UserGroupKeys = new HashSet<Guid> { Constants.Security.EditorGroupKey },
    };

    private async Task AssertConcurrentWriteCommitted()
    {
        Assert.IsNotNull(_concurrentWriter.Write, "The concurrent write was not triggered, so the test proves nothing.");
        await _concurrentWriter.Write!;
        Assert.AreEqual(_concurrentWriter.WrittenValue, KeyValueService.GetValue(ConcurrentWriter.Key));
    }

    /// <summary>
    /// Commits a write on another connection, simulating another request.
    /// </summary>
    internal sealed class ConcurrentWriter
    {
        public const string Key = "UserAndUserGroupConcurrentWriteTests";

        // Long enough for an unblocked write to commit; short enough that a write blocked behind the save's write lock
        // gives up waiting well within the lock timeout, letting the save finish and release the lock.
        private static readonly TimeSpan _waitForCommit = TimeSpan.FromMilliseconds(500);

        private bool _armed;

        private bool _readFirst;

        public Task? Write { get; private set; }

        public string? WrittenValue { get; private set; }

        public IKeyValueService? KeyValueService { get; set; }

        public void Arm(bool readFirst = false)
        {
            _armed = true;
            _readFirst = readFirst;
        }

        public void Reset()
        {
            _armed = false;
            _readFirst = false;
            Write = null;
            WrittenValue = null;
            KeyValueService = null;
        }

        public void OnSaving()
        {
            if (_armed is false)
            {
                return;
            }

            _armed = false;
            IKeyValueService keyValueService = KeyValueService
                ?? throw new InvalidOperationException("The concurrent writer has not been given a key value service.");

            if (_readFirst)
            {
                // Reads in the saving transaction, as a handler of the notification may.
                keyValueService.GetValue(Key);
            }

            var value = Guid.NewGuid().ToString();
            WrittenValue = value;

            // Don't flow the ambient scope: the write must run in its own scope, on its own connection.
            using (ExecutionContext.SuppressFlow())
            {
                Write = Task.Run(() => keyValueService.SetValue(Key, value));
            }

            Write.Wait(_waitForCommit);
        }
    }

    private sealed class ConcurrentWriteOnSavingHandler :
        INotificationHandler<UserGroupSavingNotification>,
        INotificationHandler<UserSavingNotification>
    {
        private readonly ConcurrentWriter _concurrentWriter;

        public ConcurrentWriteOnSavingHandler(ConcurrentWriter concurrentWriter) => _concurrentWriter = concurrentWriter;

        public void Handle(UserGroupSavingNotification notification) => _concurrentWriter.OnSaving();

        public void Handle(UserSavingNotification notification) => _concurrentWriter.OnSaving();
    }

    private sealed class NoOpUserInviteSender : IUserInviteSender
    {
        public Task InviteUser(UserInvitationMessage invite) => Task.CompletedTask;

        public bool CanSendInvites() => true;
    }

    private sealed class TestInviteUriProvider : IInviteUriProvider
    {
        public Task<Attempt<Uri, UserOperationStatus>> CreateInviteUriAsync(IUser invitee)
            => Task.FromResult(Attempt.SucceedWithStatus(UserOperationStatus.Success, new Uri("https://localhost/invite")));
    }

    /// <summary>
    /// Moves the test database to a file in WAL mode when the harness configures the connection.
    /// </summary>
    private sealed class WalFileDatabaseFactory : IUmbracoDatabaseFactory
    {
        // A write that can never succeed is retried by SQLite until the command times out; keep that short so a
        // failing test fails quickly.
        private const int CommandTimeoutSeconds = 5;

        private readonly IUmbracoDatabaseFactory _inner;
        private string? _filePath;

        public WalFileDatabaseFactory(IUmbracoDatabaseFactory inner) => _inner = inner;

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
                DefaultTimeout = CommandTimeoutSeconds,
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
                    System.IO.File.Delete(path);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }
        }
    }
}
