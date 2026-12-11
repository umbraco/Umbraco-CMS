import {
	combineTransactionSteps,
	Extension,
	getAttributesFromExtensions,
	getChangedRanges,
	Plugin,
} from '../../externals.js';
import type { Attributes, ExtensionAttribute, ProseMirrorNode, Transaction } from '../../externals.js';

declare module '@tiptap/core' {
	interface Commands<ReturnType> {
		htmlStyleAttribute: {
			/**
			 * Sets the raw `style` attribute.
			 * A CSS property that another attribute of the same node or mark type owns is not kept in the raw `style`,
			 * so set such a property through its owning attribute instead.
			 */
			setStyles: (style?: string, type?: string) => ReturnType;
			toggleStyles: (style?: string, type?: string) => ReturnType;
			unsetStyles: (type?: string) => ReturnType;
		};
	}
}

export interface UmbTiptapHtmlStyleAttributeOptions {
	types: Array<string>;
}

type UmbOwnersByType = Map<string, Array<ExtensionAttribute>>;

/**
 * Checks whether an attribute can own CSS properties of a node or mark type that carries a raw `style`.
 * @param {ExtensionAttribute} owner The attribute to check.
 * @param {Array<string>} types The node and mark type names that carry a raw `style`.
 * @returns {boolean} `true` when the attribute parses and renders its own value.
 */
function isOwnerCandidate({ type, name, attribute }: ExtensionAttribute, types: Array<string>): boolean {
	if (name === 'style' || !types.includes(type)) return false;
	return Boolean(attribute.parseHTML && attribute.renderHTML);
}

/**
 * Groups the attributes that parse and render their own value by the node or mark type they belong to.
 * @param {Array<ExtensionAttribute>} attributes All attributes registered with the editor.
 * @param {Array<string>} types The node and mark type names that carry a raw `style`.
 * @returns {UmbOwnersByType} The candidate owners of CSS properties, per type.
 */
function groupOwnersByType(attributes: Array<ExtensionAttribute>, types: Array<string>): UmbOwnersByType {
	const ownersByType: UmbOwnersByType = new Map();
	for (const owner of attributes) {
		if (!isOwnerCandidate(owner, types)) continue;
		const owners = ownersByType.get(owner.type) ?? [];
		owners.push(owner);
		ownersByType.set(owner.type, owners);
	}
	return ownersByType;
}

/**
 * Gets the CSS properties that an attribute renders for the value it parses from an element.
 * @param {HTMLElement} element The element carrying the raw `style`.
 * @param {ExtensionAttribute} owner The attribute that may own CSS properties.
 * @returns {Array<string>} The owned CSS property names, empty when the attribute can't be probed.
 */
function getOwnedProperties(element: HTMLElement, { name, attribute }: ExtensionAttribute): Array<string> {
	try {
		const value = attribute.parseHTML?.(element);
		if (value === null || value === undefined) return [];
		const probe = document.createElement('span');
		probe.style.cssText = attribute.renderHTML?.({ [name]: value })?.style ?? '';
		return Array.from(probe.style);
	} catch {
		// An attribute that can't be probed with a bare element is treated as owning nothing.
		return [];
	}
}

/**
 * Removes the CSS properties that another attribute of the same node or mark type parses and renders.
 * @param {string} style The raw `style` attribute value.
 * @param {Array<ExtensionAttribute>} owners The attributes that may own CSS properties.
 * @returns {string | null} The remaining styles, or `null` when none remain.
 */
function removeOwnedStyleProperties(style: string, owners: Array<ExtensionAttribute>): string | null {
	const element = document.createElement('span');
	element.style.cssText = style;

	const owned = owners.flatMap((owner) => getOwnedProperties(element, owner));
	if (!owned.length) return style;

	for (const property of owned) element.style.removeProperty(property);
	return element.style.length ? element.style.cssText : null;
}

/**
 * Gets the attributes of a node or mark without the CSS properties that another of its attributes owns.
 * @param {ProseMirrorNode['attrs']} attrs The attributes of the node or mark.
 * @param {string} type The node or mark type name.
 * @param {UmbOwnersByType} ownersByType The candidate owners of CSS properties, per type.
 * @returns {ProseMirrorNode['attrs'] | undefined} The cleaned attributes, or `undefined` when nothing changes.
 */
function getAttributesWithoutOwnedStyle(
	attrs: ProseMirrorNode['attrs'],
	type: string,
	ownersByType: UmbOwnersByType,
): ProseMirrorNode['attrs'] | undefined {
	const owners = ownersByType.get(type);
	if (!attrs.style || !owners) return undefined;

	const remaining = removeOwnedStyleProperties(attrs.style, owners);
	return remaining === attrs.style ? undefined : { ...attrs, style: remaining };
}

/**
 * Removes owned CSS properties from the raw `style` of a node and of its marks.
 * @param {Transaction} tr The transaction to record the changes in.
 * @param {ProseMirrorNode} node The node to clean.
 * @param {number} pos The position of the node.
 * @param {UmbOwnersByType} ownersByType The candidate owners of CSS properties, per type.
 */
function removeOwnedStyle(tr: Transaction, node: ProseMirrorNode, pos: number, ownersByType: UmbOwnersByType) {
	const nodeAttrs = getAttributesWithoutOwnedStyle(node.attrs, node.type.name, ownersByType);
	if (nodeAttrs) tr.setNodeMarkup(pos, undefined, nodeAttrs);

	for (const mark of node.marks) {
		const markAttrs = getAttributesWithoutOwnedStyle(mark.attrs, mark.type.name, ownersByType);
		if (markAttrs) tr.addMark(pos, pos + node.nodeSize, mark.type.create(markAttrs));
	}
}

export const HtmlStyleAttribute = Extension.create<UmbTiptapHtmlStyleAttributeOptions>({
	name: 'htmlStyleAttribute',

	addOptions() {
		return { types: [] };
	},

	addGlobalAttributes() {
		return [
			{
				types: this.options.types,
				attributes: {
					style: {
						parseHTML: (element) => (element.style.length ? element.style.cssText : null),
					},
				} as Attributes,
			},
		];
	},

	addProseMirrorPlugins() {
		const editor = this.editor;
		const types = this.options.types;
		let ownersByType: UmbOwnersByType | undefined;

		return [
			new Plugin({
				appendTransaction: (transactions, oldState, newState) => {
					if (!transactions.some((transaction) => transaction.docChanged)) return null;

					const owners = (ownersByType ??= groupOwnersByType(
						getAttributesFromExtensions(editor.extensionManager.extensions),
						types,
					));

					const tr = newState.tr;
					const ranges = getChangedRanges(combineTransactionSteps(oldState.doc, [...transactions]));
					for (const { newRange } of ranges) {
						newState.doc.nodesBetween(newRange.from, newRange.to, (node, pos) => {
							removeOwnedStyle(tr, node, pos, owners);
						});
					}

					return tr.docChanged ? tr : null;
				},
			}),
		];
	},

	addCommands() {
		return {
			setStyles:
				(style, type) =>
				({ commands }) => {
					if (!style) return false;
					const types = type ? [type] : this.options.types;
					return types.map((type) => commands.updateAttributes(type, { style })).every((response) => response);
				},
			toggleStyles:
				(style, type) =>
				({ commands, editor }) => {
					if (!style) return false;
					const types = type ? [type] : this.options.types;
					const existing = types.map((type) => editor.getAttributes(type)?.style as string).filter((x) => x);
					return existing.length ? commands.unsetStyles(type) : commands.setStyles(style, type);
				},
			unsetStyles:
				(type) =>
				({ commands }) => {
					const types = type ? [type] : this.options.types;
					return types.map((type) => commands.resetAttributes(type, 'style')).every((response) => response);
				},
		};
	},
});
