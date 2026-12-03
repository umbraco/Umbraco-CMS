using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.Configurations;

/// <summary>
/// Maps <see cref="MemberDto" /> to the member table.
/// </summary>
public class MemberDtoConfiguration : IEntityTypeConfiguration<MemberDto>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MemberDto> builder)
    {
        builder.ToTable(MemberDto.TableName);

        builder.HasKey(x => x.NodeId)
            .HasName($"PK_{MemberDto.TableName}");

        builder.Property(x => x.NodeId)
            .HasColumnName(MemberDto.PrimaryKeyColumnName)
            .ValueGeneratedNever();

        builder.Property(x => x.Email)
            .HasColumnName(MemberDto.EmailColumnName)
            .HasMaxLength(1000)
            .IsRequired()
            .HasDefaultValue(string.Empty);

        builder.Property(x => x.LoginName)
            .HasColumnName(MemberDto.LoginNameColumnName)
            .HasMaxLength(1000)
            .IsRequired()
            .HasDefaultValue(string.Empty);

        builder.Property(x => x.Password)
            .HasColumnName(MemberDto.PasswordColumnName)
            .HasMaxLength(1000)
            .IsRequired()
            .HasDefaultValue(string.Empty);

        builder.Property(x => x.PasswordConfig)
            .HasColumnName(MemberDto.PasswordConfigColumnName)
            .HasMaxLength(500);

        builder.Property(x => x.SecurityStampToken)
            .HasColumnName(MemberDto.SecurityStampTokenColumnName)
            .HasMaxLength(255);

        builder.Property(x => x.EmailConfirmedDate)
            .HasColumnName(MemberDto.EmailConfirmedDateColumnName);

        builder.Property(x => x.FailedPasswordAttempts)
            .HasColumnName(MemberDto.FailedPasswordAttemptsColumnName);

        builder.Property(x => x.IsLockedOut)
            .HasColumnName(MemberDto.IsLockedOutColumnName)
            .HasDefaultValue(false);

        builder.Property(x => x.IsApproved)
            .HasColumnName(MemberDto.IsApprovedColumnName)
            .HasDefaultValue(true);

        builder.Property(x => x.LastLoginDate)
            .HasColumnName(MemberDto.LastLoginDateColumnName);

        builder.Property(x => x.LastLockoutDate)
            .HasColumnName(MemberDto.LastLockoutDateColumnName);

        builder.Property(x => x.LastPasswordChangeDate)
            .HasColumnName(MemberDto.LastPasswordChangeDateColumnName);

        // FK: NodeId -> umbracoContent.nodeId
        builder.HasOne<ContentDto>()
            .WithMany()
            .HasForeignKey(x => x.NodeId)
            .HasConstraintName($"FK_{MemberDto.TableName}_{ContentDto.TableName}_{ContentDto.PrimaryKeyColumnName}")
            .OnDelete(DeleteBehavior.NoAction);

        // IX_cmsMember_LoginName
        builder.HasIndex(x => x.LoginName)
            .HasDatabaseName($"IX_{MemberDto.TableName}_{MemberDto.LoginNameColumnName}");
    }
}
