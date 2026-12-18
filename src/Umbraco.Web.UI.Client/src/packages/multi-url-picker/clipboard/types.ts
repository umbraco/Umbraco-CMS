import type { UmbLinkPickerLinkType } from '../link-picker-modal/types.js';

/**
 * A single link, as stored on a `link` clipboard entry.
 */
export interface UmbLinkClipboardEntryItemModel {
	type: UmbLinkPickerLinkType | null;
	unique: string | null;
	name: string | null;
	url: string | null;
	queryString: string | null;
	target: string | null;
	culture: string | null;
	icon: string | null;
}

/**
 * The value stored on a `link` clipboard entry.
 */
export type UmbLinkClipboardEntryValueModel = Array<UmbLinkClipboardEntryItemModel>;
