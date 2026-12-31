# Error Handling
[← Umbraco Backoffice](../CLAUDE.md) | [← Monorepo Root](../../../CLAUDE.md)

---

## API Errors

Every API call goes through `tryExecute`, which returns `{ data, error }`, never throws, and shows the user a notification for the error. Its behaviour, including which status codes are silent and how cancellation works, is in [Data Flow — tryExecute](./data-flow.md#tryexecute).

So callers above the data source:

- **Check `error`, don't `try`/`catch`.** Repositories, contexts and elements receive the tuple; a `try`/`catch` around them catches nothing from the request.
- **Don't add a second notification.** Before showing your own message for an `error`, check `apiErrorWasNotified(error)` (from `@umbraco-cms/backoffice/resources`). It is the single rule for whether the user was already told.
- **Handle 401, 403 and 404 in the UI.** `tryExecute` stays silent for them because the UI is expected to show the right state, for example a "not found" or "forbidden" view.

## Error Types

From `@umbraco-cms/backoffice/resources`. Check them with the static guards, not `instanceof`, since an error can cross a module boundary:

| Type | Meaning | Guard |
|---|---|---|
| `UmbError` | Base class for backoffice errors | `UmbError.isUmbError(e)` |
| `UmbApiError` | An API call failed; carries `status` and `problemDetails` | `UmbApiError.isUmbApiError(e)` |
| `UmbCancelError` | A request was aborted or timed out; not a failure to report | `UmbCancelError.isUmbCancelError(e)` |

A domain error extends `UmbError` and sets `name`, so its guard works the same way. See `src/packages/core/tree/data/tree-items-not-supported.error.ts`.

## Showing an Error

For an error the user should see that didn't come through `tryExecute`, use `umbPeekError(this, { headline, message })` from `@umbraco-cms/backoffice/notification`. Text goes through localization (the `general-add-localization` skill).

## Debugging

- **Context never arrives:** the provider must be an ancestor of the consumer in the DOM, and the token's discriminator must accept the instance. See [Context API — Resolution](./context-api.md#resolution).
- **Extension doesn't appear:** check its conditions, and that its manifest is spread into a `manifests.ts` that is reached from the package bundle.
