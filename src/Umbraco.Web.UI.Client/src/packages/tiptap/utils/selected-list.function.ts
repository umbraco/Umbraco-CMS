import { NodeSelection } from '../externals.js';
import type { Editor, ProseMirrorNode } from '../externals.js';

type SelectedList = { node: ProseMirrorNode; pos: number };
type ResolvedPosition = Editor['state']['selection']['$from'];

function isList(node: ProseMirrorNode): boolean {
	return node.type.name === 'orderedList' || node.type.name === 'bulletList';
}

function findList($pos: ResolvedPosition): SelectedList | undefined {
	for (let depth = $pos.depth; depth > 0; depth--) {
		const node = $pos.node(depth);
		if (isList(node)) return { node, pos: $pos.before(depth) };
	}
	return undefined;
}

/**
 * Resolves the innermost list containing both ends of a selection.
 * @param {Editor} editor The editor instance.
 * @returns {SelectedList | undefined} The selected list and its document position.
 */
export function getSelectedList(editor: Editor): SelectedList | undefined {
	const selection = editor.state.selection;
	if (selection instanceof NodeSelection && isList(selection.node)) {
		return { node: selection.node, pos: selection.from };
	}

	const from = findList(selection.$from);
	const to = findList(selection.$to);
	return from?.pos === to?.pos ? from : undefined;
}
