# Backoffice Search

[← Umbraco.Examine.Lucene](../CLAUDE.md)

How `BackOfficeExamineSearcher` builds and filters the unified backoffice search across content, media and members.

## BackOfficeExamineSearcher (BackOfficeExamineSearcher.cs)

Unified search for backoffice tree with user permissions.

**Search Features**:
- Node name boosting (10x for exact match, line 316-327)
- Wildcard support for partial matches (line 350-376)
- User start node filtering (lines 378-456)
- Recycle bin filtering (lines 185-191)
- Multi-language variant search (all `nodeName_{lang}` fields)

**Entity Type Routing** (lines 89-155): Member→MembersIndex, Media→InternalIndex, Document→InternalIndex

## Lucene Query Escaping

`BackOfficeExamineSearcher.BuildQuery()` (lines 193-311) handles:
- Special characters `*`, `-`, `_` removal/replacement
- Quoted phrase search (`"exact match"`)
- Query escaping via `QueryParserBase.Escape()`
- Path escaping (replace `-` with `\-`, `,` with `\,`)

## User Start Node Filtering

`BackOfficeExamineSearcher.AppendPath()` (lines 378-456) ensures users only see content they have access to:
1. Gets user's start nodes from `IBackOfficeSecurityAccessor`
2. Filters search results to paths under start nodes
3. Returns empty results if searchFrom outside user's access

