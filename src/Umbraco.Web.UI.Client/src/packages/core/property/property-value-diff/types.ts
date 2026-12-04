import type { UmbApi } from '@umbraco-cms/backoffice/extension-api';
import type { UmbDiffChange } from '@umbraco-cms/backoffice/utils';

export type * from './property-value-diff.extension.js';

export interface UmbPropertyValueDiffArgs<ValueType = unknown> {
	/** The value the comparison starts from. */
	before: ValueType | undefined;
	/** The value the comparison ends at. */
	after: ValueType | undefined;
	editorAlias: string;
	/** The data type of the property, when known, so the comparison can read the editor configuration. */
	dataTypeUnique?: string;
	/** The culture to compare, for values that hold culture variant parts; null or omitted for invariant. */
	culture?: string | null;
}

/** What a value belongs to, without the values: its editor, data type and culture. */
export type UmbPropertyValueDiffContextArgs<ValueType = unknown> = Omit<
	UmbPropertyValueDiffArgs<ValueType>,
	'before' | 'after'
>;

export interface UmbPropertyValueDiffApi<ValueType = unknown> extends UmbApi {
	diff(args: UmbPropertyValueDiffArgs<ValueType>): Promise<UmbPropertyValueDiffModel>;
	/** The value as plain text, for previews of parts that were added or removed. */
	toText?(value: ValueType | undefined, args: UmbPropertyValueDiffContextArgs<ValueType>): Promise<string>;
}

export type UmbPropertyValueDiffModel = UmbPropertyValueTextDiffModel | UmbPropertyValueEntriesDiffModel;

export interface UmbPropertyValueTextDiffModel {
	type: 'text';
	changed: boolean;
	changes: Array<UmbDiffChange>;
	/** The text is the same and only its formatting differs, so `changes` compares the formatting. */
	formattingOnly?: boolean;
}

/**
 * A value made of identifiable parts, for example blocks, compared part by part: each entry is one part that was
 * changed, added, removed, moved or replaced.
 */
export interface UmbPropertyValueEntriesDiffModel {
	type: 'entries';
	changed: boolean;
	/** Changes to the value itself, beside its parts, for example the text of a rich text value that holds blocks. */
	properties?: Array<UmbPropertyValueDiffPropertyModel>;
	entries: Array<UmbPropertyValueDiffEntryModel>;
}

export type UmbPropertyValueDiffEntryKind = 'changed' | 'added' | 'removed' | 'moved' | 'replaced';

/** How to name a part. */
export interface UmbPropertyValueDiffLabelModel {
	/** The name, shown when there is no `markdown`, and used where only text can be shown. */
	name: string;
	/** A label rendered as UFM against `value`. */
	markdown?: string;
	value?: unknown;
	/**
	 * Words of the part's content, shown after the label. Set it only when the label alone does not tell parts apart,
	 * for example a fixed label shared by parts of the same type; it is always shown when set.
	 */
	excerpt?: string;
	/**
	 * The key of what the part refers to, shown after the label. Set it only when two parts that differ would read the
	 * same, for example two media items of the same name; it is always shown when set.
	 */
	id?: string;
}

export interface UmbPropertyValueDiffPositionModel {
	/** The part holding the container, if it is not the property itself. */
	parent?: UmbPropertyValueDiffLabelModel;
	container: string;
	index: number;
	total: number;
}

export interface UmbPropertyValueDiffPropertyModel {
	alias: string;
	label: string;
	diff: UmbPropertyValueDiffModel;
}

/** A line showing what an added or removed part holds: one of its values, or a part nested in it. */
export type UmbPropertyValueDiffContentLineModel =
	| { depth: number; label: string; text: string }
	| { depth: number; part: UmbPropertyValueDiffLabelModel };

export interface UmbPropertyValueDiffEntryModel {
	key: string;
	kind: UmbPropertyValueDiffEntryKind;
	/** The parts that hold this one, outermost first. */
	path: Array<UmbPropertyValueDiffLabelModel>;
	label: UmbPropertyValueDiffLabelModel;
	properties: Array<UmbPropertyValueDiffPropertyModel>;
	move?: { from: UmbPropertyValueDiffPositionModel; to: UmbPropertyValueDiffPositionModel };
	/** What an added or removed part holds. */
	content?: Array<UmbPropertyValueDiffContentLineModel>;
	/** The number of nested parts added or removed with this one, which have no entries of their own. */
	descendants?: number;
}

/**
 * One item of a value that lists items, such as the picks of a picker, as compared by `umbDiffReferenceLists`.
 * `fields` are what is compared when the item is in both values, and what is shown when it was added or removed.
 */
export interface UmbPropertyValueDiffReferenceModel {
	key: string;
	/** The label; give its `id` the key of the referenced item, which is shown only when names would be confused. */
	label: UmbPropertyValueDiffLabelModel;
	fields: Array<UmbPropertyValueDiffReferenceFieldModel>;
}

export interface UmbPropertyValueDiffReferenceFieldModel {
	alias: string;
	label: string;
	/** What is shown. */
	value: string;
	/** What is compared, when it is not what is shown: for example the key of a picked item, shown by its name. */
	compareValue?: string;
}
