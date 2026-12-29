using Examine;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Cms.Infrastructure.Examine;

/// <summary>
/// Populates and maintains the member index used by the Examine search engine in Umbraco.
/// This ensures that member data is searchable and kept up to date within the index.
/// </summary>
public class MemberIndexPopulator : IndexPopulator<IUmbracoMemberIndex>
{
    private readonly IMemberService _memberService;
    private readonly IValueSetBuilder<IMember> _valueSetBuilder;

    /// <summary>
    /// Initializes a new instance of the <see cref="Umbraco.Cms.Infrastructure.Examine.MemberIndexPopulator"/> class.
    /// </summary>
    /// <param name="memberService">Service for accessing and managing member data.</param>
    /// <param name="valueSetBuilder">Builder for creating value sets from member entities.</param>
    public MemberIndexPopulator(IMemberService memberService, IValueSetBuilder<IMember> valueSetBuilder)
    {
        _memberService = memberService;
        _valueSetBuilder = valueSetBuilder;
    }

    protected override void PopulateIndexes(IReadOnlyList<IIndex> indexes)
    {
        if (indexes.Count == 0)
        {
            return;
        }

        const int batchSize = 1000;
        var lastId = int.MinValue;

        IMember[] members;

        // no node types specified, do all members
        // continue from the last id seen rather than by page index, so a batch doesn't re-read the rows before it
        do
        {
            members = _memberService.GetBatchAfterId(lastId, batchSize).ToArray();

            ValueSetIndexer.IndexItems(indexes, _valueSetBuilder.GetValueSets(members));

            lastId = members.Length > 0 ? members[^1].Id : lastId;
        }
        while (members.Length == batchSize);
    }
}
