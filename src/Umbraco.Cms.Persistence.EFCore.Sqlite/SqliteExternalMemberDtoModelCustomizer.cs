using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Persistence.Dtos.EFCore;
using Umbraco.Cms.Infrastructure.Persistence.EFCore;

namespace Umbraco.Cms.Persistence.EFCore.Sqlite;

/// <summary>
/// Overrides the <c>createDate</c> and <c>updateDate</c> column defaults for SQLite, matching the
/// <c>CURRENT_TIMESTAMP</c> the SQLite syntax provider writes for a current-UTC default.
/// </summary>
public class SqliteExternalMemberDtoModelCustomizer : IEFCoreModelCustomizer<ExternalMemberDto>
{
    /// <inheritdoc />
    public string? ProviderName => Constants.ProviderNames.EFCore.SQLite;

    /// <inheritdoc />
    public void Customize(EntityTypeBuilder<ExternalMemberDto> builder)
    {
        builder.Property(x => x.CreateDate)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.Property(x => x.UpdateDate)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");
    }
}
