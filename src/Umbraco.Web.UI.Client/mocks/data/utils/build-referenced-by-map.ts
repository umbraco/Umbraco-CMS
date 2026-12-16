import type {
	UmbMockDocumentModel,
	UmbMockElementModel,
	UmbMockMediaModel,
	UmbMockTrackedReferenceItemModel,
} from '../mock-data-set.types.js';

export interface UmbBuildReferencedByMapArgs {
	document?: Array<UmbMockDocumentModel>;
	element?: Array<UmbMockElementModel>;
	media?: Array<UmbMockMediaModel>;
}

function collectMatchingIds(value: unknown, knownIds: ReadonlySet<string>, found: Set<string>): void {
	if (typeof value === 'string') {
		if (knownIds.has(value)) found.add(value);
	} else if (Array.isArray(value)) {
		for (const item of value) collectMatchingIds(item, knownIds, found);
	} else if (value && typeof value === 'object') {
		for (const item of Object.values(value)) collectMatchingIds(item, knownIds, found);
	}
}

/**
 * Builds a map of target id to the items referencing it, by scanning every document property value
 * for strings that equal the id of a known document or media item.
 * Nested values (for example block data) are scanned too.
 * The referencing items are stored by id only; the reference endpoints read the rest from the mock DB.
 * @param args The mock entities to scan.
 * @returns The referencing items, keyed by the id of the item they reference.
 */
export function buildReferencedByMap(
	args: UmbBuildReferencedByMapArgs,
): Record<string, Array<UmbMockTrackedReferenceItemModel>> {
	const documents = args.document ?? [];
	const elements = (args.element ?? []).filter((x) => !x.isFolder && !x.isTrashed && x.documentType);
	const media = args.media ?? [];

	const knownIds = new Set<string>([
		...documents.map((x) => x.id),
		...elements.map((x) => x.id),
		...media.map((x) => x.id),
	]);
	const map: Record<string, Array<UmbMockTrackedReferenceItemModel>> = {};

	const addReferences = (
		referencing: Array<{ id: string; values: unknown }>,
		$type: 'DocumentReferenceResponseModel' | 'ElementReferenceResponseModel' | 'MediaReferenceResponseModel',
	) => {
		for (const entity of referencing) {
			const targetIds = new Set<string>();
			collectMatchingIds(entity.values, knownIds, targetIds);
			targetIds.delete(entity.id);

			for (const targetId of targetIds) (map[targetId] ??= []).push({ $type, id: entity.id });
		}
	};

	addReferences(documents, 'DocumentReferenceResponseModel');
	addReferences(elements, 'ElementReferenceResponseModel');
	addReferences(media, 'MediaReferenceResponseModel');

	return map;
}
