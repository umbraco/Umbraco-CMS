# Testing

[← Umbraco Backoffice](../CLAUDE.md) | [← Monorepo Root](../../../CLAUDE.md)

---

## Test Layers

1. **Client tests** (this project) — unit and element tests run in Chromium with Vitest browser mode. API calls are answered by **MSW** handlers, so no backend is needed.
2. **E2E acceptance tests** — Playwright against a real CMS install, in [`tests/Umbraco.Tests.AcceptanceTest/`](../../../tests/Umbraco.Tests.AcceptanceTest/CLAUDE.md). The `e2e/` folder in this project holds only a small installer smoke test.

## Testing Priority by Code Area

The closer code is to the foundation, the wider the blast radius when it breaks.

| Priority | Area | Rationale |
|----------|------|-----------|
| **Critical** | `src/libs/` | Framework foundations used by everything. Changes here **must** have tests. |
| **High** | `src/packages/core/` | UI framework infrastructure. Classes (contexts, controllers, managers, repositories) should be covered by unit tests. Element tests are important but secondary. |
| **Standard** | `src/packages/*` (CMS packages) | Domain features. Tests are valuable and encouraged, but these areas also have coverage from the E2E acceptance tests. |

This is a guide for where to invest first, not a reason to skip tests for CMS packages.

## Where Things Live

| What | Where |
|---|---|
| Unit tests | `*.test.ts`, next to the source file |
| MSW handlers | `mocks/msw-handlers/` (one folder or file per resource) |
| In-memory mock databases | `mocks/db/` |
| Mock data sets | `mocks/data/` |
| Shared test helpers | `utils/test-utils.ts`, imported as `@umbraco-cms/internal/test-utils` |
| Example tests | `examples/**/*.test.ts` |

## Conventions

**MSW handlers** take `http` and `HttpResponse` from the global, and build paths with `umbracoPath`:

```typescript
const { http, HttpResponse } = window.MockServiceWorker;
import { umbracoPath } from '@umbraco-cms/backoffice/utils';

export const handlers = [
	http.get(umbracoPath('/my-resource/:id'), ({ params }) => HttpResponse.json({ id: params.id })),
];
```

**Length assertions** use Chai's `lengthOf`, which reports the collection on failure, not just the number:

```typescript
expect(element.selection).to.have.lengthOf(3);     // ✅ "expected [ '1', '2' ] to have a length of 3 but got 2"
expect(element.selection.length).to.equal(3);      // ❌ "expected 2 to equal 3"
```

**Element tests** check accessibility with `await expect(element).to.be.accessible()`.

**Imports**: `expect` comes from `vitest`, and `fixture`, `html`, `waitUntil` and the other DOM helpers from `@open-wc/testing-helpers`.

**Callback-style tests**: Vitest has no `done` argument. Write new tests with `async`/`await`; existing callback tests wrap their body in `withDone((done) => …)` from `@umbraco-cms/internal/test-utils`.

**Real keyboard and pointer input** (`userEvent` from `vitest/browser`) goes to whichever test frame has focus, so a file that uses it must be listed in `interactionTestFiles` in `vitest.config.ts`.

**Unhandled errors and rejections** fail the run, unless listed in `knownUnhandledErrors` in `vitest.config.ts`. Most entries name one test file. The entry for context lookups cancelled during fixture teardown applies to every file, so a test whose element can't find a context it needs won't fail on that error.

**UUI components that measure themselves** (for example `uui-tab-group`) can raise `ResizeObserver loop` errors that fail every test in the file. Wrap such tests with `ignoreResizeObserverLoopErrors()` from `@umbraco-cms/internal/test-utils`.

Don't test generated code (the OpenAPI client, icons).

## Running Tests

All test commands are in [Commands](./commands.md#test-commands). To run one file:

```bash
npm test -- my-component.test.ts
```
