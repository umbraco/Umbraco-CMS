import { UMB_MEMBER_ENTITY_TYPE } from '../entity.js';
import type { UmbMemberSearchItemModel, UmbMemberSearchRequestArgs } from './types.js';
import type { UmbSearchDataSource } from '@umbraco-cms/backoffice/search';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { MemberService } from '@umbraco-cms/backoffice/external/backend-api';
import { tryExecute } from '@umbraco-cms/backoffice/resources';
import type { UmbDataSourceResponse, UmbPagedModel } from '@umbraco-cms/backoffice/repository';

/**
 * A data source for the Rollback that fetches data from the server
 * @class UmbMemberSearchServerDataSource
 * @implements {UmbSearchDataSource}
 */
export class UmbMemberSearchServerDataSource implements UmbSearchDataSource<
	UmbMemberSearchItemModel,
	UmbMemberSearchRequestArgs
> {
	#host: UmbControllerHost;

	/**
	 * Creates an instance of UmbMemberSearchServerDataSource.
	 * @param {UmbControllerHost} host - The controller host for this controller to be appended to
	 * @memberof UmbMemberSearchServerDataSource
	 */
	constructor(host: UmbControllerHost) {
		this.#host = host;
	}

	/**
	 * Get a list of versions for a data
	 * @param {UmbMemberSearchRequestArgs} args - The arguments for the search
	 * @returns {Promise<UmbDataSourceResponse<UmbPagedModel<UmbMemberSearchItemModel>>>} The search results.
	 * @memberof UmbMemberSearchServerDataSource
	 */
	async search(
		args: UmbMemberSearchRequestArgs,
	): Promise<UmbDataSourceResponse<UmbPagedModel<UmbMemberSearchItemModel>>> {
		const allowedMemberTypeIds = args.allowedContentTypes?.map((memberReference) => memberReference.unique) ?? [];

		// Searches the member collection, so searching is subject to the same access as listing members.
		const { data, error } = await tryExecute(
			this.#host,
			MemberService.getFilterMember({
				query: {
					filter: args.query,
					// The collection filters on a single member type, so several allowed types are filtered below instead.
					memberTypeId: allowedMemberTypeIds.length === 1 ? allowedMemberTypeIds[0] : undefined,
					skip: args.paging?.skip,
					take: args.paging?.take,
				},
			}),
		);

		if (data) {
			const items =
				allowedMemberTypeIds.length > 1
					? data.items.filter((item) => allowedMemberTypeIds.includes(item.memberType.id))
					: data.items;

			const mappedItems: Array<UmbMemberSearchItemModel> = items.map((item) => {
				return {
					href: 'section/member-management/workspace/member/edit/' + item.id,
					entityType: UMB_MEMBER_ENTITY_TYPE,
					unique: item.id,
					name: item.variants[0].name || '',
					kind: item.kind,
					memberType: {
						unique: item.memberType.id,
						icon: item.memberType.icon,
						collection: item.memberType.collection ? { unique: item.memberType.collection.id } : null,
					},
					variants: item.variants.map((variant) => {
						return {
							name: variant.name,
							culture: variant.culture || null,
						};
					}),
				};
			});

			// The server total keeps later pages reachable, though a filtered page can hold fewer items.
			return { data: { items: mappedItems, total: data.total } };
		}

		return { error };
	}
}
