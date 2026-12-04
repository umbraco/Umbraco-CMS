using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.Configurations;

/// <summary>
/// Maps <see cref="ExternalLoginTokenDto" /> to the external login token table.
/// </summary>
public class ExternalLoginTokenDtoConfiguration : IEntityTypeConfiguration<ExternalLoginTokenDto>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ExternalLoginTokenDto> builder)
    {
        builder.ToTable(ExternalLoginTokenDto.TableName);

        builder.HasKey(x => x.Id)
            .HasName($"PK_{ExternalLoginTokenDto.TableName}");

        builder.Property(x => x.Id)
            .HasColumnName(ExternalLoginTokenDto.PrimaryKeyColumnName)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.ExternalLoginId)
            .HasColumnName(ExternalLoginTokenDto.ExternalLoginIdColumnName);

        builder.Property(x => x.Name)
            .HasColumnName(ExternalLoginTokenDto.NameColumnName)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(x => x.Value)
            .HasColumnName(ExternalLoginTokenDto.ValueColumnName)
            .IsRequired();

        // The SQLite provider overrides the default with CURRENT_TIMESTAMP through SqliteExternalLoginTokenDtoModelCustomizer.
        builder.Property(x => x.CreateDate)
            .HasColumnName(ExternalLoginTokenDto.CreateDateColumnName)
            .HasDefaultValueSql("GETUTCDATE()");

        // FK: ExternalLoginId -> umbracoExternalLogin.id
        builder.HasOne<ExternalLoginDto>()
            .WithMany()
            .HasForeignKey(x => x.ExternalLoginId)
            .HasConstraintName($"FK_{ExternalLoginTokenDto.TableName}_{ExternalLoginDto.TableName}_{ExternalLoginDto.PrimaryKeyColumnName}")
            .OnDelete(DeleteBehavior.NoAction);

        // IX_umbracoExternalLoginToken_Name (unique on externalLoginId + name)
        builder.HasIndex(x => new { x.ExternalLoginId, x.Name })
            .IsUnique()
            .HasDatabaseName($"IX_{ExternalLoginTokenDto.TableName}_Name");
    }
}
