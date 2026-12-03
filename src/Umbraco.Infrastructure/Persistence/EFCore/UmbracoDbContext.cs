using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore.Migrations;
using WebhookDto = Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.WebhookDto;

namespace Umbraco.Cms.Infrastructure.Persistence.EFCore;

/// <summary>
/// The Entity Framework Core database context for Umbraco CMS.
/// </summary>
/// <remarks>
/// To autogenerate migrations use the following commands
/// and insure the 'src/Umbraco.Web.UI/appsettings.json' have a connection string set with the right provider.
///
/// Create a migration for each provider.
/// <code>dotnet ef migrations add %Name% -s src/Umbraco.Web.UI -p src/Umbraco.Cms.Persistence.EFCore.SqlServer -c UmbracoDbContext</code>
///
/// <code>dotnet ef migrations add %Name% -s src/Umbraco.Web.UI -p src/Umbraco.Cms.Persistence.EFCore.Sqlite -c UmbracoDbContext</code>
///
/// Remove the last migration for each provider.
/// <code>dotnet ef migrations remove -s src/Umbraco.Web.UI -p src/Umbraco.Cms.Persistence.EFCore.SqlServer</code>
///
/// <code>dotnet ef migrations remove -s src/Umbraco.Web.UI -p src/Umbraco.Cms.Persistence.EFCore.Sqlite</code>
///
/// To find documentation about this way of working with the context see
/// https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/providers?tabs=dotnet-core-cli#using-one-context-type
/// </remarks>
public class UmbracoDbContext : DbContext
{
    private readonly IEFCoreModelCustomizer[] _modelCustomizers;

    /// <summary>
    /// Initializes a new instance of the <see cref="UmbracoDbContext"/> class.
    /// </summary>
    /// <param name="options">The options to be used by the DbContext.</param>
    /// <param name="modelCustomizers">Provider-specific model customizers to apply during model creation.</param>
    [SetsRequiredMembers]
    public UmbracoDbContext(DbContextOptions<UmbracoDbContext> options, IEnumerable<IEFCoreModelCustomizer> modelCustomizers)
        : base(ConfigureOptions(options))
        => _modelCustomizers = modelCustomizers.ToArray();

    public required DbSet<WebhookDto> Webhooks { get; set; }

    public required DbSet<LastSyncedDto> LastSynced { get; set; }

    public required DbSet<CacheInstructionDto> CacheInstructions { get; set; }

    public required DbSet<KeyValueDto> KeyValue { get; set; }

    public required DbSet<LanguageDto> Language { get; set; }

    public required DbSet<DomainDto> Domains { get; set; }

    public required DbSet<NodeDto> Nodes { get; set; }

    public required DbSet<LogDto> Logs { get; set; }

    public required DbSet<UserDto> Users { get; set; }

    public required DbSet<UserGroupDto> UserGroups { get; set; }

    public required DbSet<UserGroup2GranularPermissionDto> UserGroup2GranularPermissions { get; set; }

    public required DbSet<UserStartNodeDto> UserStartNodes { get; set; }

    public required DbSet<User2NodeNotifyDto> User2NodeNotifies { get; set; }

    public required DbSet<AuditEntryDto> AuditEntries { get; set; }

    public required DbSet<LongRunningOperationDto> LongRunningOperations { get; set; }

    public required DbSet<RelationDto> Relations { get; set; }

    public required DbSet<RelationTypeDto> RelationTypes { get; set; }

    public required DbSet<ContentVersionCleanupPolicyDto> ContentVersionCleanupPolicies { get; set; }

    public required DbSet<AccessDto> Access { get; set; }

    public required DbSet<AccessRuleDto> AccessRules { get; set; }

    public required DbSet<DistributedJobDto> DistributedJob { get; set; }

    public required DbSet<ContentDto> Content { get; set; }

    public required DbSet<ContentVersionDto> ContentVersions { get; set; }

    public required DbSet<ContentVersionCultureVariationDto> ContentVersionCultureVariations { get; set; }

    public required DbSet<DocumentDto> Documents { get; set; }

    public required DbSet<DocumentVersionDto> DocumentVersions { get; set; }

    public required DbSet<DocumentCultureVariationDto> DocumentCultureVariations { get; set; }

    public required DbSet<ElementDto> Elements { get; set; }

    public required DbSet<ElementVersionDto> ElementVersions { get; set; }

    public required DbSet<ElementCultureVariationDto> ElementCultureVariations { get; set; }

    public required DbSet<MediaVersionDto> MediaVersions { get; set; }

    public required DbSet<DocumentUrlDto> DocumentUrls { get; set; }

    public required DbSet<DocumentUrlAliasDto> DocumentUrlAliases { get; set; }

    public required DbSet<PropertyDataDto> PropertyData { get; set; }

    public required DbSet<ContentScheduleDto> ContentSchedules { get; set; }

    public required DbSet<DataTypeDto> DataTypes { get; set; }

    public required DbSet<ContentTypeDto> ContentTypes { get; set; }

    public required DbSet<ConsentDto> Consents { get; set; }

    public required DbSet<DictionaryDto> DictionaryEntries { get; set; }

    public required DbSet<ContentType2ContentTypeDto> ContentTypeComposition { get; set; }

    public required DbSet<ContentTypeAllowedContentTypeDto> ContentTypeAllowedContentTypes { get; set; }

    public required DbSet<ContentTypeTemplateDto> ContentTypeTemplates { get; set; }

    public required DbSet<PropertyTypeGroupDto> PropertyTypeGroups { get; set; }

    public required DbSet<PropertyTypeDto> PropertyTypes { get; set; }

    public required DbSet<MemberPropertyTypeDto> MemberPropertyTypes { get; set; }

    public required DbSet<TagDto> Tags { get; set; }

    public required DbSet<TagRelationshipDto> TagRelationships { get; set; }

    public required DbSet<RedirectUrlDto> RedirectUrls { get; set; }

    public required DbSet<TemplateDto> Templates { get; set; }

    /// <summary>
    /// Gets or sets the rows of the member table.
    /// </summary>
    public required DbSet<MemberDto> Members { get; set; }

    /// <summary>
    /// Gets or sets the rows of the member group link table.
    /// </summary>
    public required DbSet<Member2MemberGroupDto> Member2MemberGroups { get; set; }

    /// <summary>
    /// Gets or sets the rows of the external member table.
    /// </summary>
    public required DbSet<ExternalMemberDto> ExternalMembers { get; set; }

    /// <summary>
    /// Gets or sets the rows of the external member group link table.
    /// </summary>
    public required DbSet<ExternalMember2MemberGroupDto> ExternalMember2MemberGroups { get; set; }

    /// <summary>
    /// Gets or sets the rows of the external login table.
    /// </summary>
    public required DbSet<ExternalLoginDto> ExternalLogins { get; set; }

    /// <summary>
    /// Gets or sets the rows of the external login token table.
    /// </summary>
    public required DbSet<ExternalLoginTokenDto> ExternalLoginTokens { get; set; }

    private static DbContextOptions<UmbracoDbContext> ConfigureOptions(DbContextOptions<UmbracoDbContext> options)
    {
        var coreExtensions = options.FindExtension<Microsoft.EntityFrameworkCore.Infrastructure.CoreOptionsExtension>();
        IServiceProvider? serviceProvider = coreExtensions?.ApplicationServiceProvider;
        serviceProvider ??= StaticServiceProvider.Instance;
        if (serviceProvider == null)
        {
            // If the service provider is null, we cannot resolve the connection string or migration provider.
            throw new InvalidOperationException("The service provider is not configured. Ensure that UmbracoDbContext is registered correctly.");
        }

        IOptionsMonitor<ConnectionStrings>? connectionStringsOptionsMonitor = serviceProvider?.GetRequiredService<IOptionsMonitor<ConnectionStrings>>();

        ConnectionStrings? connectionStrings = connectionStringsOptionsMonitor?.CurrentValue;

        if (string.IsNullOrWhiteSpace(connectionStrings?.ConnectionString))
        {
            ILogger<UmbracoDbContext>? logger = serviceProvider?.GetRequiredService<ILogger<UmbracoDbContext>>();
            logger?.LogCritical("No connection string was found, cannot setup Umbraco EF Core context");

            // we're throwing an exception here to make it abundantly clear that one should never utilize (or have a
            // dependency on) the DbContext before the connection string has been initialized by the installer.
            throw new InvalidOperationException("No connection string was found, cannot setup Umbraco EF Core context");
        }

        IEnumerable<IMigrationProviderSetup>? migrationProviders = serviceProvider?.GetServices<IMigrationProviderSetup>();
        IMigrationProviderSetup? migrationProvider = migrationProviders?.FirstOrDefault(x => x.ProviderName.CompareProviderNames(connectionStrings.ProviderName));

        if (migrationProvider == null && connectionStrings.ProviderName != null)
        {
            throw new InvalidOperationException($"No migration provider found for provider name {connectionStrings.ProviderName}");
        }

        var optionsBuilder = new DbContextOptionsBuilder<UmbracoDbContext>(options);
        migrationProvider?.Setup(optionsBuilder, connectionStrings.ConnectionString);
        return optionsBuilder.Options;
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        string? activeProvider = Database.ProviderName;

        foreach (IEFCoreModelCustomizer customizer in _modelCustomizers)
        {
            if (customizer.ProviderName is null
                || activeProvider is null
                || customizer.ProviderName.Equals(activeProvider, StringComparison.OrdinalIgnoreCase))
            {
                customizer.Apply(modelBuilder);
            }
        }

        foreach (IMutableEntityType entity in modelBuilder.Model.GetEntityTypes())
        {
            // Prefix OpenIddict tables with "umbraco", we only want to do this for OpenIddict because our own tables are not consistent.
            if (entity.ClrType.Assembly.FullName!.StartsWith("OpenIddict"))
            {
                entity.SetTableName(Core.Constants.DatabaseSchema.TableNamePrefix + entity.GetTableName());
            }
        }
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);

        optionsBuilder.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        // Umbraco's schema maps every byte/short CLR property to an int column (SqlSyntaxProviderBase resolves
        // both to IntColumnDefinition). NPoco narrows on read, but EF Core's strict materializer throws an
        // InvalidCastException reading an int column into a byte/short property on SQL Server. Convert globally so
        // the EF model matches the actual column type.
        configurationBuilder.Properties<byte>().HaveConversion<int>();
        configurationBuilder.Properties<short>().HaveConversion<int>();
    }

    /// <summary>
    /// A Update or Insert helper. If there's nothing to update, this method inserts.
    /// </summary>
    /// <param name="dto">The specific DTO to be Upserted.</param>
    /// <param name="updateMethod">The specific update method, should return an int of rows affected.</param>
    /// <typeparam name="TDto">The DTO Type.</typeparam>
    public async Task UpsertAsync<TDto>(
        TDto dto,
        Func<Task<int>> updateMethod)
        where TDto : class
    {
        var rowsAffected = await updateMethod();

        if (rowsAffected == 0)
        {
            await Set<TDto>().AddAsync(dto);
            await SaveChangesAsync();
        }
    }
}
