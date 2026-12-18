import { UmbTiptapToolbarElementApiBase } from '../tiptap-toolbar-element-api-base.js';
import { hasClassNames, splitClassNames } from '../../utils/class-names.function.js';
import { getSelectedList } from '../../utils/selected-list.function.js';
import type { MetaTiptapToolbarStyleMenuItem } from '../../extensions/types.js';
import type { ChainedCommands, Editor, ProseMirrorNode } from '../../externals.js';

type UmbTiptapToolbarStyleMenuCommandType = {
	type: string;
	command?: (chain: ChainedCommands) => ChainedCommands;
	isActive?: (editor?: Editor) => boolean | undefined;
};

type UmbTiptapToolbarStyleMenuItemData = NonNullable<MetaTiptapToolbarStyleMenuItem['data']>;

export default class UmbTiptapToolbarStyleMenuApi extends UmbTiptapToolbarElementApiBase {
	#headingCommand(level: 1 | 2 | 3 | 4 | 5 | 6): UmbTiptapToolbarStyleMenuCommandType {
		return {
			type: 'heading',
			command: (chain) => chain.toggleHeading({ level }),
			isActive: (editor) => editor?.isActive('heading', { level }),
		};
	}

	readonly #commands: Record<string, UmbTiptapToolbarStyleMenuCommandType> = {
		h1: this.#headingCommand(1),
		h2: this.#headingCommand(2),
		h3: this.#headingCommand(3),
		h4: this.#headingCommand(4),
		h5: this.#headingCommand(5),
		h6: this.#headingCommand(6),
		p: { type: 'paragraph', command: (chain) => chain.setParagraph() },
		a: { type: 'umbLink', command: (chain) => chain.ensureUmbLink({ href: '#' }) },
		blockquote: { type: 'blockquote', command: (chain) => chain.toggleBlockquote() },
		code: { type: 'code', command: (chain) => chain.toggleCode() },
		codeBlock: { type: 'codeBlock', command: (chain) => chain.toggleCodeBlock() },
		div: { type: 'div', command: (chain) => chain.toggleNode('div', 'paragraph') },
		em: { type: 'italic', command: (chain) => chain.toggleItalic() },
		ol: { type: 'orderedList', command: (chain) => chain.toggleOrderedList() },
		strong: { type: 'bold', command: (chain) => chain.toggleBold() },
		s: { type: 'strike', command: (chain) => chain.toggleStrike() },
		span: { type: 'span', command: (chain) => chain.toggleMark('span') },
		u: { type: 'underline', command: (chain) => chain.toggleUnderline() },
		ul: { type: 'bulletList', command: (chain) => chain.toggleBulletList() },
	};

	override isActive(editor?: Editor, item?: MetaTiptapToolbarStyleMenuItem) {
		if (!editor || !item?.data) return false;

		const { tag } = item.data;
		if (tag) return this.#isTagActive(editor, tag, item.data);
		return this.#hasAttributesAroundSelection(editor, item.data);
	}

	#isTagActive(editor: Editor, tag: string, data: UmbTiptapToolbarStyleMenuItemData): boolean {
		const ext = this.#commands[tag];
		if (!ext) return false;
		if (this.#isAttributedList(tag, data.id, data.class)) {
			const list = getSelectedList(editor);
			if (!list || list.node.type.name !== ext.type) return false;
			return this.#hasAttributes(list.node.attrs, data);
		}
		const tagMatch = ext.isActive?.(editor) ?? editor.isActive(ext.type) ?? false;
		return tagMatch && this.#hasAttributes(editor.getAttributes(ext.type), data);
	}

	#hasAttributesAroundSelection(editor: Editor, data: UmbTiptapToolbarStyleMenuItemData): boolean {
		// Mirrors the range `editor.getAttributes(type)` reads, so the item is active exactly when toggling it
		// would remove something, never the reverse.
		return (
			this.#hasNodeWithAttributes(editor, data) ||
			this.#hasAncestorNodeWithAttributes(editor, data) ||
			this.#hasMarkWithAttributes(editor, data)
		);
	}

	#hasAncestorNodeWithAttributes(editor: Editor, data: UmbTiptapToolbarStyleMenuItemData): boolean {
		const { $from } = editor.state.selection;
		for (let depth = $from.depth; depth > 0; depth--) {
			if (this.#hasAttributes($from.node(depth).attrs, data)) return true;
		}
		return false;
	}

	#hasNodeWithAttributes(editor: Editor, data: UmbTiptapToolbarStyleMenuItemData): boolean {
		return this.#someNodeAroundSelection(editor, (node) => this.#hasAttributes(node.attrs, data));
	}

	#hasMarkWithAttributes(editor: Editor, data: UmbTiptapToolbarStyleMenuItemData): boolean {
		const { state } = editor;
		const { empty } = state.selection;

		if (empty) {
			const marks = [...(state.storedMarks ?? []), ...state.selection.$head.marks()];
			return marks.some((mark) => this.#hasAttributes(mark.attrs, data));
		}

		return this.#someNodeAroundSelection(editor, (node) =>
			node.marks.some((mark) => this.#hasAttributes(mark.attrs, data)),
		);
	}

	#someNodeAroundSelection(editor: Editor, predicate: (node: ProseMirrorNode) => boolean): boolean {
		const { from, to } = editor.state.selection;
		let matched = false;
		editor.state.doc.nodesBetween(from, to, (node) => {
			if (matched) return false;
			matched = predicate(node);
			return !matched;
		});
		return matched;
	}

	#hasAttributes(attrs: Record<string, unknown>, data: UmbTiptapToolbarStyleMenuItemData): boolean {
		const { id, class: className } = data;
		const idMatch = !id ? true : attrs.id === id;
		const classMatch = !className ? true : hasClassNames(attrs.class, className);
		return idMatch && classMatch;
	}

	#isAttributedList(tag?: string, id?: string, className?: string): boolean {
		if (tag !== 'ol' && tag !== 'ul') return false;
		return !!(id || className);
	}

	#toggleListClass(attrs: Record<string, unknown>, className?: string): void {
		if (!className || !('class' in attrs)) return;
		const classes = splitClassNames(attrs.class);
		const toggleClasses = splitClassNames(className);
		const next = hasClassNames(attrs.class, className)
			? classes.filter((name) => !toggleClasses.includes(name))
			: [...new Set([...classes, ...toggleClasses])];
		attrs.class = next.join(' ') || null;
	}

	#toggleListId(attrs: Record<string, unknown>, id?: string): void {
		if (!id || !('id' in attrs)) return;
		attrs.id = attrs.id === id ? null : id;
	}

	#executeListAttributes(editor: Editor, tag?: string, id?: string, className?: string, type?: string): boolean {
		if (!this.#isAttributedList(tag, id, className)) return false;
		const list = getSelectedList(editor);
		if (!list || list.node.type.name !== type) {
			// Do not toggle a list if the selection crosses list boundaries.
			return !list && (editor.isActive('orderedList') || editor.isActive('bulletList'));
		}

		const attrs = { ...list.node.attrs };
		this.#toggleListClass(attrs, className);
		this.#toggleListId(attrs, id);
		editor
			.chain()
			.focus()
			.command(({ tr }) => {
				tr.setNodeMarkup(list.pos, undefined, attrs);
				return true;
			})
			.run();
		return true;
	}

	override execute(editor?: Editor, item?: MetaTiptapToolbarStyleMenuItem) {
		if (!editor || !item?.data) return;
		const { tag, id, class: className } = item.data;
		const ext = tag ? this.#commands[tag] : null;
		if (this.#executeListAttributes(editor, tag, id, className, ext?.type)) return;

		const focus = editor.chain().focus();
		(ext?.command?.(focus) ?? focus).toggleId(id, ext?.type).toggleClassName(className, ext?.type).run();
	}
}
