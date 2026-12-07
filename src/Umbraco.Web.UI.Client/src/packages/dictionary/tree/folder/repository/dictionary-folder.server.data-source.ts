import { UMB_DICTIONARY_FOLDER_ENTITY_TYPE } from '../entity.js';
import type { UmbFolderModel } from '@umbraco-cms/backoffice/tree';
import { DictionaryService } from '@umbraco-cms/backoffice/external/backend-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { tryExecute } from '@umbraco-cms/backoffice/resources';
import { UmbId } from '@umbraco-cms/backoffice/id';
import type {
	UmbDataSourceErrorResponse,
	UmbDataSourceResponse,
	UmbDetailDataSource,
} from '@umbraco-cms/backoffice/repository';

/**
 * A data source for a Dictionary folder that fetches data from the server
 * @class UmbDictionaryFolderServerDataSource
 * @implements {UmbDetailDataSource<UmbFolderModel>}
 */
export class UmbDictionaryFolderServerDataSource implements UmbDetailDataSource<UmbFolderModel> {
	#host: UmbControllerHost;

	/**
	 * Creates an instance of UmbDictionaryFolderServerDataSource.
	 * @param {UmbControllerHost} host - The controller host for this controller to be appended to
	 * @memberof UmbDictionaryFolderServerDataSource
	 */
	constructor(host: UmbControllerHost) {
		this.#host = host;
	}

	/**
	 * Creates a scaffold for a Dictionary folder
	 * @param {Partial<UmbFolderModel>} [preset] - The preset data to populate the scaffold with.
	 * @returns {Promise<UmbDataSourceResponse<UmbFolderModel>>} The dictionary folder scaffold.
	 * @memberof UmbDictionaryFolderServerDataSource
	 */
	async createScaffold(preset?: Partial<UmbFolderModel>): Promise<UmbDataSourceResponse<UmbFolderModel>> {
		const scaffold: UmbFolderModel = {
			entityType: UMB_DICTIONARY_FOLDER_ENTITY_TYPE,
			unique: UmbId.new(),
			name: '',
			...preset,
		};

		return { data: scaffold };
	}

	/**
	 * Fetches a Dictionary folder from the server
	 * @param {string} unique - The unique identifier of the folder to fetch.
	 * @returns {Promise<UmbDataSourceResponse<UmbFolderModel>>} The dictionary folder.
	 * @memberof UmbDictionaryFolderServerDataSource
	 */
	async read(unique: string): Promise<UmbDataSourceResponse<UmbFolderModel>> {
		if (!unique) throw new Error('Unique is missing');

		const { data, error } = await tryExecute(
			this.#host,
			DictionaryService.getDictionaryFolderById({
				path: { id: unique },
			}),
		);

		if (data) {
			const mappedData: UmbFolderModel = {
				entityType: UMB_DICTIONARY_FOLDER_ENTITY_TYPE,
				unique: data.id,
				name: data.name,
			};

			return { data: mappedData };
		}

		return { error };
	}

	/**
	 * Creates a Dictionary folder on the server
	 * @param {UmbFolderModel} model - The folder to create.
	 * @param {string | null} parentUnique - The unique identifier of the parent folder, or null for the root.
	 * @returns {Promise<UmbDataSourceResponse<UmbFolderModel>>} The created dictionary folder.
	 * @memberof UmbDictionaryFolderServerDataSource
	 */
	async create(model: UmbFolderModel, parentUnique: string | null): Promise<UmbDataSourceResponse<UmbFolderModel>> {
		if (!model) throw new Error('Model is missing');
		if (!model.unique) throw new Error('Unique is missing');
		if (!model.name) throw new Error('Name is missing');

		const body = {
			id: model.unique,
			parent: parentUnique ? { id: parentUnique } : null,
			name: model.name,
		};

		const { error } = await tryExecute(
			this.#host,
			DictionaryService.postDictionaryFolder({
				body,
			}),
		);

		if (!error) {
			return this.read(model.unique);
		}

		return { error };
	}

	/**
	 * Updates a Dictionary folder on the server
	 * @param {UmbFolderModel} model - The folder to update.
	 * @returns {Promise<UmbDataSourceResponse<UmbFolderModel>>} The updated dictionary folder.
	 * @memberof UmbDictionaryFolderServerDataSource
	 */
	async update(model: UmbFolderModel): Promise<UmbDataSourceResponse<UmbFolderModel>> {
		if (!model.unique) throw new Error('Unique is missing');
		if (!model.name) throw new Error('Folder name is missing');

		const { error } = await tryExecute(
			this.#host,
			DictionaryService.putDictionaryFolderById({
				path: { id: model.unique },
				body: { name: model.name },
			}),
		);

		if (!error) {
			return this.read(model.unique);
		}

		return { error };
	}

	/**
	 * Deletes a Dictionary folder on the server
	 * @param {string} unique - The unique identifier of the folder to delete.
	 * @returns {Promise<UmbDataSourceErrorResponse>} The result of the delete operation.
	 * @memberof UmbDictionaryFolderServerDataSource
	 */
	async delete(unique: string): Promise<UmbDataSourceErrorResponse> {
		if (!unique) throw new Error('Unique is missing');
		return tryExecute(
			this.#host,
			DictionaryService.deleteDictionaryFolderById({
				path: { id: unique },
			}),
		);
	}
}
