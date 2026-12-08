import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import {
	UMB_DOCUMENT_ENTITY_TYPE,
	UmbDocumentItemRepository,
	type UmbDocumentItemModel,
} from '@umbraco-cms/backoffice/document';
import { UmbLocalizationController } from '@umbraco-cms/backoffice/localization-api';
import { UMB_MEDIA_ENTITY_TYPE, UmbMediaItemRepository } from '@umbraco-cms/backoffice/media';
import { UMB_MEMBER_ENTITY_TYPE, UmbMemberItemRepository } from '@umbraco-cms/backoffice/member';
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

interface UmbPickedReference {
	type: string;
	unique: string;
}

const UDI_TYPES: Record<string, string> = {
	document: UMB_DOCUMENT_ENTITY_TYPE,
	media: UMB_MEDIA_ENTITY_TYPE,
	member: UMB_MEMBER_ENTITY_TYPE,
};

/**
 * Compares two picker values that hold references to documents, media or members, pick by pick, naming each pick
 * after the item it references. Reads both the value the editor works with and the value as stored (UDIs).
 */
export class UmbContentPickerPropertyValueDiffApi extends UmbControllerBase implements UmbPropertyValueDiffApi {
	#localize = new UmbLocalizationController(this);
	#documents = new UmbDocumentItemRepository(this);
	#media = new UmbMediaItemRepository(this);
	#members = new UmbMemberItemRepository(this);

	async diff(args: UmbPropertyValueDiffArgs): Promise<UmbPropertyValueDiffModel> {
		const before = pickedReferencesOf(args.before);
		const after = pickedReferencesOf(args.after);
		const names = await this.#names([...before, ...after], args.culture ?? null);
		return umbDiffReferenceLists(
			before.map((x) => this.#reference(x, names)),
			after.map((x) => this.#reference(x, names)),
		);
	}

	async toText(value: unknown, args: UmbPropertyValueDiffContextArgs): Promise<string> {
		const references = pickedReferencesOf(value);
		const names = await this.#names(references, args.culture ?? null);
		return references.map((x) => this.#nameOf(x, names)).join(', ');
	}

	#reference(reference: UmbPickedReference, names: Map<string, string>): UmbPropertyValueDiffReferenceModel {
		return { key: reference.unique, label: { name: this.#nameOf(reference, names), id: reference.unique }, fields: [] };
	}

	#nameOf(reference: UmbPickedReference, names: Map<string, string>): string {
		return names.get(reference.unique) ?? this.#localize.term('propertyValueDiff_unknownItem');
	}

	async #names(references: Array<UmbPickedReference>, culture: string | null): Promise<Map<string, string>> {
		const loaders: Record<string, UmbPickedNamesLoader> = {
			[UMB_DOCUMENT_ENTITY_TYPE]: async (uniques) =>
				((await this.#documents.requestItems(uniques)).data ?? []).map((x) => [x.unique, documentNameOf(x, culture)]),
			[UMB_MEDIA_ENTITY_TYPE]: async (uniques) =>
				((await this.#media.requestItems(uniques)).data ?? []).map((x) => [x.unique, x.name]),
			[UMB_MEMBER_ENTITY_TYPE]: async (uniques) =>
				((await this.#members.requestItems(uniques)).data ?? []).map((x) => [x.unique, x.name]),
		};
		const names = new Map<string, string>();
		for (const [type, load] of Object.entries(loaders)) {
			const uniques = [...new Set(references.filter((x) => x.type === type).map((x) => x.unique))];
			if (!uniques.length) continue;
			for (const [unique, name] of await load(uniques)) if (name) names.set(unique, name);
		}
		return names;
	}
}

/** Loads the names of picked items of one type, by unique. */
type UmbPickedNamesLoader = (uniques: Array<string>) => Promise<Array<[string, string | undefined]>>;

/**
 * The name of a document in a culture, else in its first variant.
 * @param {UmbDocumentItemModel} item - The document item.
 * @param {string | null} culture - The culture.
 * @returns {string | undefined} The name.
 */
function documentNameOf(item: UmbDocumentItemModel, culture: string | null): string | undefined {
	return (item.variants.find((x) => x.culture === culture) ?? item.variants[0])?.name;
}

/**
 * The picks of a picker value: references, uniques, UDIs, a comma separated list of UDIs, or any of these as JSON.
 * Exported for tests.
 * @param {unknown} value - The value.
 * @returns {Array<UmbPickedReference>} The picks.
 */
export function pickedReferencesOf(value: unknown): Array<UmbPickedReference> {
	const parsed = umbParsePropertyValue(value);
	if (Array.isArray(parsed)) {
		return parsed
			.map((x) => (typeof x === 'string' ? fromString(x.trim()) : (x as UmbPickedReference | null)))
			.filter((x): x is UmbPickedReference => typeof x?.unique === 'string' && !!x.unique);
	}
	if (typeof parsed === 'string') return pickedReferencesOf(parsed.split(','));
	return [];
}

/**
 * A pick given as a unique or a UDI.
 * @param {string} value - The unique or UDI.
 * @returns {UmbPickedReference | undefined} The pick, or nothing for a malformed UDI or one of another kind of item.
 */
function fromString(value: string): UmbPickedReference | undefined {
	if (!value) return undefined;
	// A bare unique is how the Document Picker holds its pick while it is edited.
	if (!value.startsWith('umb://')) return { type: UMB_DOCUMENT_ENTITY_TYPE, unique: value };
	const type = UDI_TYPES[value.slice('umb://'.length).split('/')[0]];
	if (!type) return undefined;
	try {
		return { type, unique: getGuidFromUdi(value) };
	} catch {
		return undefined;
	}
}

export { UmbContentPickerPropertyValueDiffApi as api };
