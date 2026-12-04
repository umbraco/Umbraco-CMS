using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore.Configurations;

/// <summary>
/// Maps <see cref="Member2MemberGroupDto" /> to the member-to-member-group link table.
/// </summary>
public class Member2MemberGroupDtoConfiguration : IEntityTypeConfiguration<Member2MemberGroupDto>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Member2MemberGroupDto> builder)
    {
        builder.ToTable(Member2MemberGroupDto.TableName);

        builder.HasKey(x => new { x.Member, x.MemberGroup })
            .HasName($"PK_{Member2MemberGroupDto.TableName}");

        builder.Property(x => x.Member)
            .HasColumnName(Member2MemberGroupDto.MemberColumnName);

        builder.Property(x => x.MemberGroup)
            .HasColumnName(Member2MemberGroupDto.MemberGroupColumnName);

        // FK: Member -> cmsMember.nodeId
        builder.HasOne<MemberDto>()
            .WithMany()
            .HasForeignKey(x => x.Member)
            .HasConstraintName($"FK_{Member2MemberGroupDto.TableName}_{MemberDto.TableName}_{MemberDto.PrimaryKeyColumnName}")
            .OnDelete(DeleteBehavior.NoAction);

        // FK: MemberGroup -> umbracoNode.id
        builder.HasOne<NodeDto>()
            .WithMany()
            .HasForeignKey(x => x.MemberGroup)
            .HasConstraintName($"FK_{Member2MemberGroupDto.TableName}_{NodeDto.TableName}_{NodeDto.PrimaryKeyColumnName}")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
