import type { UmbLinkPickerLink } from '../../link-picker-modal/types.js';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { UMB_DOCUMENT_ENTITY_TYPE, UmbDocumentItemRepository } from '@umbraco-cms/backoffice/document';
import { UmbLocalizationController } from '@umbraco-cms/backoffice/localization-api';
import { UMB_MEDIA_ENTITY_TYPE, UmbMediaItemRepository } from '@umbraco-cms/backoffice/media';
import {
	umbDiffReferenceLists,
	umbParsePropertyValue,
	type UmbPropertyValueDiffApi,
	type UmbPropertyValueDiffArgs,
	type UmbPropertyValueDiffContextArgs,
	type UmbPropertyValueDiffModel,
	type UmbPropertyValueDiffReferenceModel,
} from '@umbraco-cms/backoffice/property';
import { getGuidFromUdi } from '@umbraco-cms/backoffice/utils';

/**
 * Compares two Multi URL Picker values link by link. A link without a name is named after the document or media it
 * points to, or its URL.
 */
export class UmbMultiUrlPickerPropertyValueDiffApi
	extends UmbControllerBase
	implements UmbPropertyValueDiffApi<Array<UmbLinkPickerLink>>
{
	#localize = new UmbLocalizationController(this);
	#documents = new UmbDocumentItemRepository(this);
	#media = new UmbMediaItemRepository(this);

	async diff(args: UmbPropertyValueDiffArgs<Array<UmbLinkPickerLink>>): Promise<UmbPropertyValueDiffModel> {
		const before = multiUrlPickerLinksOf(args.before);
		const after = multiUrlPickerLinksOf(args.after);
		const names = await this.#names([...before, ...after], args.culture ?? null);
		return umbDiffReferenceLists(
			before.map((link) => this.#reference(link, names)),
			after.map((link) => this.#reference(link, names)),
		);
	}

	async toText(
		value: Array<UmbLinkPickerLink> | undefined,
		args: UmbPropertyValueDiffContextArgs<Array<UmbLinkPickerLink>>,
	): Promise<string> {
		const links = multiUrlPickerLinksOf(value);
		const names = await this.#names(links, args.culture ?? null);
		return links.map((link) => this.#reference(link, names).label.name).join(', ');
	}

	#reference(link: UmbLinkPickerLink, names: Map<string, string>): UmbPropertyValueDiffReferenceModel {
		const url = `${link.url ?? ''}${link.queryString ?? ''}`;
		const name = link.name || (link.unique ? names.get(link.unique) : undefined) || url;
		return {
			// A link to a document or media item is known by its target and anchor, an external link by its URL.
			key: link.unique ? `${link.unique}${link.queryString ?? ''}` : url || name || '',
			label: { name: name || this.#localize.term('defaultdialogs_link'), id: link.unique ?? (url || undefined) },
			fields: [
				{ alias: 'name', label: this.#localize.term('general_name'), value: link.name ?? '' },
				{ alias: 'url', label: this.#localize.term('general_url'), value: url },
				{ alias: 'target', label: this.#localize.term('content_target'), value: link.target ?? '' },
			],
		};
	}

	/**
	 * The names of the documents and media that links without a name of their own point to.
	 * @param {Array<UmbLinkPickerLink>} links - The links.
	 * @param {string | null} culture - The culture to name documents in.
	 * @returns {Promise<Map<string, string>>} The names, by unique.
	 */
	async #names(links: Array<UmbLinkPickerLink>, culture: string | null): Promise<Map<string, string>> {
		const loaders: Record<string, UmbLinkNamesLoader> = {
			[UMB_DOCUMENT_ENTITY_TYPE]: async (uniques) =>
				((await this.#documents.requestItems(uniques)).data ?? []).map((x) => [
					x.unique,
					(x.variants.find((v) => v.culture === culture) ?? x.variants[0])?.name,
				]),
			[UMB_MEDIA_ENTITY_TYPE]: async (uniques) =>
				((await this.#media.requestItems(uniques)).data ?? []).map((x) => [x.unique, x.name]),
		};
		const unnamed = links.filter((x) => !x.name && x.unique);
		const names = new Map<string, string>();
		for (const [type, load] of Object.entries(loaders)) {
			const uniques = [...new Set(unnamed.filter((x) => x.type === type).map((x) => x.unique!))];
			if (!uniques.length) continue;
			for (const [unique, name] of await load(uniques)) if (name) names.set(unique, name);
		}
		return names;
	}
}

/** Loads the names of the items of one type that links point to, by unique. */
type UmbLinkNamesLoader = (uniques: Array<string>) => Promise<Array<[string, string | undefined]>>;

/**
 * The links of a Multi URL Picker value, given as an array or as JSON. Exported for tests.
 * @param {unknown} value - The value.
 * @returns {Array<UmbLinkPickerLink>} The links.
 */
export function multiUrlPickerLinksOf(value: unknown): Array<UmbLinkPickerLink> {
	const parsed = umbParsePropertyValue(value);
	if (!Array.isArray(parsed)) return [];
	return parsed.filter((x) => x && typeof x === 'object').map(withUnique);
}

/**
 * A link as stored may name its target by UDI rather than by unique and type.
 * @param {UmbLinkPickerLink & { udi?: string | null }} link - The link.
 * @returns {UmbLinkPickerLink} The link with its unique and type.
 */
function withUnique(link: UmbLinkPickerLink & { udi?: string | null }): UmbLinkPickerLink {
	if (link.unique || !link.udi) return link;
	const type = /^umb:\/\/(document|media)\//.exec(link.udi)?.[1];
	if (!type) return link;
	let unique: string;
	try {
		unique = getGuidFromUdi(link.udi);
	} catch {
		// A malformed UDI names no target: the link is then known by its URL.
		return link;
	}
	return { ...link, unique, type: type === 'document' ? UMB_DOCUMENT_ENTITY_TYPE : UMB_MEDIA_ENTITY_TYPE };
}

export { UmbMultiUrlPickerPropertyValueDiffApi as api };
