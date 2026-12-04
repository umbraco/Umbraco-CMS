using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.Configurations;

/// <summary>
/// Maps <see cref="ExternalMember2MemberGroupDto" /> to the external-member-to-member-group link table.
/// </summary>
public class ExternalMember2MemberGroupDtoConfiguration : IEntityTypeConfiguration<ExternalMember2MemberGroupDto>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ExternalMember2MemberGroupDto> builder)
    {
        builder.ToTable(ExternalMember2MemberGroupDto.TableName);

        builder.HasKey(x => new { x.ExternalMemberId, x.MemberGroupId })
            .HasName($"PK_{ExternalMember2MemberGroupDto.TableName}");

        builder.Property(x => x.ExternalMemberId)
            .HasColumnName(ExternalMember2MemberGroupDto.ExternalMemberIdColumnName);

        builder.Property(x => x.MemberGroupId)
            .HasColumnName(ExternalMember2MemberGroupDto.MemberGroupIdColumnName);

        // FK: ExternalMemberId -> umbracoExternalMember.id
        builder.HasOne<ExternalMemberDto>()
            .WithMany()
            .HasForeignKey(x => x.ExternalMemberId)
            .HasConstraintName($"FK_{ExternalMember2MemberGroupDto.TableName}_{ExternalMemberDto.TableName}_{ExternalMemberDto.PrimaryKeyColumnName}")
            .OnDelete(DeleteBehavior.NoAction);

        // FK: MemberGroupId -> umbracoNode.id
        builder.HasOne<NodeDto>()
            .WithMany()
            .HasForeignKey(x => x.MemberGroupId)
            .HasConstraintName($"FK_{ExternalMember2MemberGroupDto.TableName}_{NodeDto.TableName}_{NodeDto.PrimaryKeyColumnName}")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
