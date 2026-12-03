using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.Configurations;

/// <summary>
/// Maps <see cref="ExternalMemberDto" /> to the external member table.
/// </summary>
public class ExternalMemberDtoConfiguration : IEntityTypeConfiguration<ExternalMemberDto>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ExternalMemberDto> builder)
    {
        builder.ToTable(ExternalMemberDto.TableName);

        builder.HasKey(x => x.Id)
            .HasName($"PK_{ExternalMemberDto.TableName}");

        builder.Property(x => x.Id)
            .HasColumnName(ExternalMemberDto.PrimaryKeyColumnName)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.Key)
            .HasColumnName(ExternalMemberDto.KeyColumnName);

        builder.Property(x => x.Email)
            .HasColumnName(ExternalMemberDto.EmailColumnName)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(x => x.UserName)
            .HasColumnName(ExternalMemberDto.UserNameColumnName)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasColumnName(ExternalMemberDto.NameColumnName)
            .HasMaxLength(1000);

        builder.Property(x => x.IsApproved)
            .HasColumnName(ExternalMemberDto.IsApprovedColumnName)
            .HasDefaultValue(true);

        builder.Property(x => x.IsLockedOut)
            .HasColumnName(ExternalMemberDto.IsLockedOutColumnName)
            .HasDefaultValue(false);

        builder.Property(x => x.LastLoginDate)
            .HasColumnName(ExternalMemberDto.LastLoginDateColumnName);

        builder.Property(x => x.LastLockoutDate)
            .HasColumnName(ExternalMemberDto.LastLockoutDateColumnName);

        // The SQLite provider overrides both date defaults with CURRENT_TIMESTAMP through SqliteExternalMemberDtoModelCustomizer.
        builder.Property(x => x.CreateDate)
            .HasColumnName(ExternalMemberDto.CreateDateColumnName)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.Property(x => x.UpdateDate)
            .HasColumnName(ExternalMemberDto.UpdateDateColumnName)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.Property(x => x.SecurityStamp)
            .HasColumnName(ExternalMemberDto.SecurityStampColumnName)
            .HasMaxLength(255);

        builder.Property(x => x.ProfileData)
            .HasColumnName(ExternalMemberDto.ProfileDataColumnName);

        // IX_umbracoExternalMember_Key (unique)
        builder.HasIndex(x => x.Key)
            .IsUnique()
            .HasDatabaseName($"IX_{ExternalMemberDto.TableName}_Key");

        // IX_umbracoExternalMember_Email
        builder.HasIndex(x => x.Email)
            .HasDatabaseName($"IX_{ExternalMemberDto.TableName}_Email");

        // IX_umbracoExternalMember_UserName
        builder.HasIndex(x => x.UserName)
            .HasDatabaseName($"IX_{ExternalMemberDto.TableName}_UserName");
    }
}
