import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';

export const UmbCanonicalUniqueWorkspaceRedirectControllerAlias = Symbol(
	'UmbCanonicalUniqueWorkspaceRedirectControllerAlias',
);

/**
 * The minimal shape this controller needs from a workspace context — intentionally not a public interface, since
 * it exists only to keep this controller's own dependency narrow.
 */
type UmbCanonicalUniqueWorkspaceRedirectControllerWorkspaceContext = {
	readonly modalContext?: unknown;
};

/**
 * Moves the workspace URL to the canonical unique of the open entity, for when the entity was requested by another
 * form of its unique that the server also accepts (for example, a GUID without hyphens).
 * @internal
 */
export class UmbCanonicalUniqueWorkspaceRedirectController extends UmbControllerBase {
	#workspaceContext: UmbCanonicalUniqueWorkspaceRedirectControllerWorkspaceContext;

	/**
	 * @param {UmbControllerHost} host - The controller host for this controller to be appended to
	 * @param {UmbCanonicalUniqueWorkspaceRedirectControllerWorkspaceContext} workspaceContext - The workspace context whose URL should follow the canonical unique.
	 */
	constructor(
		host: UmbControllerHost,
		workspaceContext: UmbCanonicalUniqueWorkspaceRedirectControllerWorkspaceContext,
	) {
		super(host, UmbCanonicalUniqueWorkspaceRedirectControllerAlias);
		this.#workspaceContext = workspaceContext;
	}

	/**
	 * Replaces the requested unique in the URL path with the canonical unique, when the path holds it as a segment.
	 * @param {string} requestedUnique - The unique the workspace was opened with.
	 * @param {string} canonicalUnique - The unique the server identifies the entity by.
	 */
	redirect(requestedUnique: string, canonicalUnique: string): void {
		if (requestedUnique === canonicalUnique) return;

		// In a modal, rewriting window.history would unwind the whole modal stack, not just this layer.
		if (this.#workspaceContext.modalContext) return;

		const segments = window.location.pathname.split('/');
		const index = segments.indexOf(encodeURIComponent(requestedUnique));
		if (index === -1) return;

		segments[index] = encodeURIComponent(canonicalUnique);
		window.history.replaceState(null, '', segments.join('/') + window.location.search + window.location.hash);
	}
}
