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
			setStyles: (style?: string, type?: string) => ReturnType;
			toggleStyles: (style?: string, type?: string) => ReturnType;
			unsetStyles: (type?: string) => ReturnType;
		};
	}
}

export interface UmbTiptapHtmlStyleAttributeOptions {
	types: Array<string>;
}

/**
 * Removes the CSS properties that another attribute of the same node or mark type parses and renders.
 * @param {string} style The raw `style` attribute value.
 * @param {Array<ExtensionAttribute>} owners The attributes that may own CSS properties.
 * @param {string} type The node or mark type name.
 * @returns {string | null} The remaining styles, or `null` when none remain.
 */
function removeOwnedStyleProperties(style: string, owners: Array<ExtensionAttribute>, type: string): string | null {
	const element = document.createElement('span');
	element.style.cssText = style;

	const owned = new Set<string>();
	const probe = document.createElement('span');
	for (const { type: ownerType, name, attribute } of owners) {
		if (ownerType !== type) continue;
		const value = attribute.parseHTML?.(element);
		if (value === null || value === undefined) continue;
		probe.style.cssText = attribute.renderHTML?.({ [name]: value })?.style ?? '';
		for (const property of Array.from(probe.style)) owned.add(property);
	}

	for (const property of owned) element.style.removeProperty(property);
	return element.style.length ? element.style.cssText : null;
}

/**
 * Removes owned CSS properties from the raw `style` of a node and of its marks.
 * @param {Transaction} tr The transaction to record the changes in.
 * @param {ProseMirrorNode} node The node to clean.
 * @param {number} pos The position of the node.
 * @param {Array<string>} types The node and mark type names that carry a raw `style`.
 * @param {Array<ExtensionAttribute>} owners The attributes that may own CSS properties.
 */
function removeOwnedStylesFromNode(
	tr: Transaction,
	node: ProseMirrorNode,
	pos: number,
	types: Array<string>,
	owners: Array<ExtensionAttribute>,
) {
	const style = node.attrs.style;
	if (style && types.includes(node.type.name)) {
		const remaining = removeOwnedStyleProperties(style, owners, node.type.name);
		if (remaining !== style) tr.setNodeMarkup(pos, undefined, { ...node.attrs, style: remaining });
	}

	for (const mark of node.marks) {
		const markStyle = mark.attrs.style;
		if (!markStyle || !types.includes(mark.type.name)) continue;
		const remaining = removeOwnedStyleProperties(markStyle, owners, mark.type.name);
		if (remaining === markStyle) continue;
		tr.addMark(pos, pos + node.nodeSize, mark.type.create({ ...mark.attrs, style: remaining }));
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
		let owners: Array<ExtensionAttribute> | undefined;

		return [
			new Plugin({
				appendTransaction: (transactions, oldState, newState) => {
					if (!transactions.some((transaction) => transaction.docChanged)) return null;

					owners ??= getAttributesFromExtensions(editor.extensionManager.extensions).filter(
						({ name, attribute }) => name !== 'style' && attribute.parseHTML && attribute.renderHTML,
					);

					const tr = newState.tr;
					const ranges = getChangedRanges(combineTransactionSteps(oldState.doc, [...transactions]));
					for (const { newRange } of ranges) {
						newState.doc.nodesBetween(newRange.from, newRange.to, (node, pos) => {
							removeOwnedStylesFromNode(tr, node, pos, types, owners!);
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
