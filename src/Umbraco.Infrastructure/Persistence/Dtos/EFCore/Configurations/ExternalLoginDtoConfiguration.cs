using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.Configurations;

/// <summary>
/// Maps <see cref="ExternalLoginDto" /> to the external login table.
/// </summary>
public class ExternalLoginDtoConfiguration : IEntityTypeConfiguration<ExternalLoginDto>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ExternalLoginDto> builder)
    {
        builder.ToTable(ExternalLoginDto.TableName);

        builder.HasKey(x => x.Id)
            .HasName($"PK_{ExternalLoginDto.TableName}");

        builder.Property(x => x.Id)
            .HasColumnName(ExternalLoginDto.PrimaryKeyColumnName)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.UserOrMemberKey)
            .HasColumnName(ExternalLoginDto.UserOrMemberKeyColumnName);

        builder.Property(x => x.LoginProvider)
            .HasColumnName(ExternalLoginDto.LoginProviderColumnName)
            .HasMaxLength(400)
            .IsRequired();

        builder.Property(x => x.ProviderKey)
            .HasColumnName(ExternalLoginDto.ProviderKeyColumnName)
            .HasMaxLength(4000)
            .IsRequired();

        // The SQLite provider overrides the default with CURRENT_TIMESTAMP through SqliteExternalLoginDtoModelCustomizer.
        builder.Property(x => x.CreateDate)
            .HasColumnName(ExternalLoginDto.CreateDateColumnName)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.Property(x => x.UserData)
            .HasColumnName(ExternalLoginDto.UserDataColumnName);

        // IX_umbracoExternalLogin_userOrMemberKey
        builder.HasIndex(x => x.UserOrMemberKey)
            .HasDatabaseName($"IX_{ExternalLoginDto.TableName}_{ExternalLoginDto.UserOrMemberKeyColumnName}");

        // IX_umbracoExternalLogin_LoginProvider (unique on loginProvider + userOrMemberKey)
        builder.HasIndex(x => new { x.LoginProvider, x.UserOrMemberKey })
            .IsUnique()
            .HasDatabaseName($"IX_{ExternalLoginDto.TableName}_LoginProvider");

        // IX_umbracoExternalLogin_ProviderKey (loginProvider + providerKey)
        builder.HasIndex(x => new { x.LoginProvider, x.ProviderKey })
            .HasDatabaseName($"IX_{ExternalLoginDto.TableName}_ProviderKey");
    }
}
