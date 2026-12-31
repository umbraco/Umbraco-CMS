import type { UmbMemberItemModel } from '../item/types.js';
import type { UmbMemberTypeEntityType } from '@umbraco-cms/backoffice/member-type';
import type { UmbSearchRequestArgs } from '@umbraco-cms/backoffice/search';

export interface UmbMemberSearchItemModel extends UmbMemberItemModel {
	href: string;
}

export interface UmbMemberSearchRequestArgs extends UmbSearchRequestArgs {
	/**
	 * Narrows the results to the member type when one is given. With several, the results can include members of
	 * other types, so a picker should still check the member type of each result.
	 */
	allowedContentTypes?: Array<{ unique: string; entityType: UmbMemberTypeEntityType }>;
}
