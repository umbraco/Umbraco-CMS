import type { UmbSortChildrenOfByFieldArgs } from '@umbraco-cms/backoffice/tree';

/**
 * Arguments for sorting the children of a Media by a single field on the server.
 */
export interface UmbSortChildrenOfMediaByFieldArgs extends UmbSortChildrenOfByFieldArgs {
	/**
	 * The culture whose variant name to sort by. Omitted to sort by the app culture.
	 */
	culture?: string;
}
