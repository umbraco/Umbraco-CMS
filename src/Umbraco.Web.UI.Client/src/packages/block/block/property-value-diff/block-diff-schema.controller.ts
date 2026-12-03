import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { UmbContentTypeStructureManager } from '@umbraco-cms/backoffice/content-type';
import { UmbDataTypeDetailRepository } from '@umbraco-cms/backoffice/data-type';
import {
	UmbDocumentTypeDetailRepository,
	type UmbDocumentTypeDetailModel,
} from '@umbraco-cms/backoffice/document-type';
import type { UmbBlockTypeBaseModel } from '@umbraco-cms/backoffice/block-type';

export interface UmbBlockDiffElementTypeModel {
	name: string;
	/** The properties by alias, with `order` their position as the editor shows them, over tabs and groups. */
	properties: Map<string, { name: string; dataTypeUnique?: string; order: number }>;
}

export interface UmbBlockDiffBlockConfigModel {
	/** The label of each block type, by content element type key. */
	labels: Map<string, string>;
	/** The alias of each area, by area key. */
	areas: Map<string, string>;
}

/** A block type as configured on a Block List, Block Grid, Single Block or Rich Text data type. */
type UmbBlockDiffBlockType = UmbBlockTypeBaseModel & { areas?: Array<{ key: string; alias: string }> };

/**
 * Loads, once each, the element types and block editor configurations a block comparison names things by.
 */
export class UmbBlockDiffSchemaController extends UmbControllerBase {
	#elementTypes = new Map<string, Promise<UmbBlockDiffElementTypeModel | undefined>>();
	#blockConfigs = new Map<string, Promise<UmbBlockDiffBlockConfigModel>>();
	#contentTypeRepository = new UmbDocumentTypeDetailRepository(this);
	#dataTypeRepository = new UmbDataTypeDetailRepository(this);

	elementType(unique: string): Promise<UmbBlockDiffElementTypeModel | undefined> {
		return loadOnce(this.#elementTypes, unique, () => this.#loadElementType(unique));
	}

	blockConfig(dataTypeUnique: string | undefined): Promise<UmbBlockDiffBlockConfigModel> {
		if (!dataTypeUnique) return Promise.resolve(emptyBlockConfig());
		return loadOnce(this.#blockConfigs, dataTypeUnique, () => this.#loadBlockConfig(dataTypeUnique));
	}

	async #loadElementType(unique: string): Promise<UmbBlockDiffElementTypeModel | undefined> {
		// Not destroyed once read: it goes on observing what it loaded, and is destroyed with this controller.
		const structure = new UmbContentTypeStructureManager<UmbDocumentTypeDetailModel>(this, this.#contentTypeRepository);
		try {
			const { data } = await structure.loadType(unique);
			if (!data) return undefined;
			const properties = await structure.getContentTypeProperties();
			const containers = new Map(structure.getContentTypes().flatMap((x) => x.containers.map((c) => [c.id, c])));
			// The sort orders from the outermost container down to the property: a sort order only orders its siblings.
			const sortPath = (containerId: string | undefined): Array<number> => {
				const container = containerId ? containers.get(containerId) : undefined;
				return container ? [...sortPath(container.parent?.id), container.sortOrder] : [];
			};
			const ranked = properties
				.map((property, index) => ({
					property,
					path: [...sortPath(property.container?.id), property.sortOrder, index],
				}))
				.sort((a, b) => compareSortPaths(a.path, b.path));
			return {
				name: data.name,
				properties: new Map(
					ranked.map(({ property }, order) => [
						property.alias,
						{ name: property.name, dataTypeUnique: property.dataType?.unique, order },
					]),
				),
			};
		} catch {
			return undefined;
		}
	}

	async #loadBlockConfig(dataTypeUnique: string): Promise<UmbBlockDiffBlockConfigModel> {
		const config = emptyBlockConfig();
		try {
			const { data } = await this.#dataTypeRepository.requestByUnique(dataTypeUnique);
			const blocks = data?.values.find((x) => x.alias === 'blocks')?.value as Array<UmbBlockDiffBlockType> | undefined;
			for (const block of Array.isArray(blocks) ? blocks : []) {
				if (block.label) config.labels.set(block.contentElementTypeKey, block.label);
				for (const area of block.areas ?? []) config.areas.set(area.key, area.alias);
			}
		} catch {
			// Blocks are then named by their element type, and areas by their key.
		}
		return config;
	}
}

/**
 * A configuration that names nothing.
 * @returns {UmbBlockDiffBlockConfigModel} The configuration.
 */
function emptyBlockConfig(): UmbBlockDiffBlockConfigModel {
	return { labels: new Map(), areas: new Map() };
}

/**
 * Compares two sort paths, outermost sort order first.
 * @param {Array<number>} a - The first path.
 * @param {Array<number>} b - The second path.
 * @returns {number} Negative when `a` comes first.
 */
function compareSortPaths(a: Array<number>, b: Array<number>): number {
	for (let i = 0; i < Math.min(a.length, b.length); i++) {
		if (a[i] !== b[i]) return a[i] - b[i];
	}
	return a.length - b.length;
}

/**
 * What a map holds for a key, loading and keeping it the first time it is asked for.
 * @param {Map<string, T>} map - The map.
 * @param {string} key - The key.
 * @param {() => T} load - Loads what the map holds for the key.
 * @returns {T} What the map holds for the key.
 */
function loadOnce<T>(map: Map<string, T>, key: string, load: () => T): T {
	if (!map.has(key)) map.set(key, load());
	return map.get(key)!;
}
