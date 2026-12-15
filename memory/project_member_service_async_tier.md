---
name: project_member_service_async_tier
description: "HISTORY ONLY: IMemberService and IMediaService once implemented the async content service tier by delegating to sync members; both are real async EF Core services since the media (01-12-2026) and member (15-12-2026) campaigns"
metadata:
  type: project
---

On `v18/feature/ef-core-document-repository` (merge of 2026-09-22), `IMemberService` gained
`IAsyncContentServiceBase<IMember>`; `MemberService` implements `GetByIdAsync`, `SaveAsync` and
`CheckDataIntegrityAsync` by delegating to the existing synchronous members. Members are **not**
backed by an async repository — nothing about the data path changed.

It exists because two branches collided: `ef-core-repositories` moved `MemberContentEditingService`
onto `AsyncContentEditingServiceBase` (forced — `IMemberTypeService` had become async-only, and the
sync `ContentEditingServiceBase` requires `IContentTypeBaseService`), while the document-repository
branch tightened that base's `TContentService` constraint to `IAsyncContentServiceBase<TContent>`.
The user chose this over relaxing the constraint. The XML docs on both `IAsyncContentServiceBase`
interfaces were updated — they previously said members never implement it.

**Why:** the delegating implementations look like an unfinished migration and invite someone to
"finish" them. They are load-bearing only for the generic constraint.

**How to apply:** when members or media get an async repository, replace the delegating bodies rather
than adding a parallel API.

Update 2026-09-28: merging ef-core-repositories (EF Core media type repository, #23970) moved
`MediaEditingService` onto `AsyncContentEditingServiceWithSortingBase`, so `IMediaService` got the same
delegating tier (`GetByIdAsync`, `SaveAsync`, `CheckDataIntegrityAsync`) and the editing service resolves
`Guid? parentKey` to ids through the sync media service. No content service is outside the tier any more.

**Superseded 15-12-2026:** both tiers are now real. The media campaign (done 01-12-2026) and the member campaign (done 15-12-2026) made `IMediaService` and `IMemberService` async and Guid-keyed over EF Core repositories, and the content tier's interface is now `IContentServiceBase<T>` (the `Async` prefix is gone). Nothing here delegates to sync members any more; keep this note only as history.
