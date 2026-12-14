import type { UmbContentRollbackVersionDetailModel, UmbContentRollbackVersionItemModel } from './types.js';
import type { UmbApi } from '@umbraco-cms/backoffice/extension-api';

export interface UmbContentRollbackRepository extends UmbApi {
	requestVersionsByEntityId(
		id: string,
		culture?: string,
	): Promise<{ data?: { items: Array<UmbContentRollbackVersionItemModel>; total: number }; error?: unknown }>;

	requestVersionById(id: string): Promise<{ data?: UmbContentRollbackVersionDetailModel; error?: unknown }>;

	setPreventCleanup(versionId: string, preventCleanup: boolean): Promise<{ error?: unknown }>;

	/**
	 * Roll an entity back to a version
	 * @param {string} versionId - The version unique identifier.
	 * @param {string} [culture] - The culture to roll back.
	 * @param {string} [entityUnique] - The unique of the entity the version belongs to, for implementations that need it.
	 */
	rollback(versionId: string, culture?: string, entityUnique?: string): Promise<{ error?: unknown }>;
}
