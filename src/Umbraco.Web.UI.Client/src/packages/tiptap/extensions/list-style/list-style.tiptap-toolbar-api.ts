import { UmbTiptapToolbarElementApiBase } from '../tiptap-toolbar-element-api-base.js';
import { getSelectedList } from '../../utils/selected-list.function.js';
import type { Editor } from '../../externals.js';
import type { MetaTiptapToolbarMenuItem } from '../types.js';

const orderedStyles = ['decimal', 'decimal-leading-zero', 'lower-alpha', 'upper-alpha', 'lower-roman', 'upper-roman'];
const bulletStyles = ['disc', 'circle', 'square'];

function isAllowedStyle(type: string, value: string): boolean {
	const allowed = type === 'orderedList' ? orderedStyles : bulletStyles;
	return value === '' || allowed.includes(value);
}

function setListStyle(style: CSSStyleDeclaration, value: string): void {
	if (value) {
		style.listStyleType = value;
	} else {
		style.removeProperty('list-style-type');
	}
}

export default class UmbTiptapToolbarListStyleExtensionApi extends UmbTiptapToolbarElementApiBase {
	#getList(editor?: Editor) {
		if (!editor) return undefined;
		const list = getSelectedList(editor);
		const type = this.manifest?.meta.alias === 'orderedListStyles' ? 'orderedList' : 'bulletList';
		return list && list.node.type.name === type && 'style' in list.node.attrs ? list : undefined;
	}

	#getStyle(value: unknown) {
		const element = document.createElement('div');
		if (typeof value === 'string') element.style.cssText = value;
		return element.style;
	}

	override isDisabled(editor?: Editor) {
		return super.isDisabled(editor) || !this.#getList(editor);
	}

	override isActive(editor?: Editor, item?: MetaTiptapToolbarMenuItem) {
		const list = this.#getList(editor);
		if (!list) return false;
		if (!item) return true;
		return this.#getStyle(list.node.attrs.style).listStyleType === item.data;
	}

	override execute(editor?: Editor, item?: MetaTiptapToolbarMenuItem) {
		const list = this.#getList(editor);
		if (!editor || !list) return;
		if (typeof item?.data !== 'string') return;

		if (!isAllowedStyle(list.node.type.name, item.data)) return;

		const style = this.#getStyle(list.node.attrs.style);
		setListStyle(style, item.data);
		editor
			.chain()
			.focus()
			.command(({ tr }) => {
				tr.setNodeMarkup(list.pos, undefined, { ...list.node.attrs, style: style.cssText || null });
				return true;
			})
			.run();
	}
}
