import { NodeSelection } from '../externals.js';
import type { Editor, ProseMirrorNode } from '../externals.js';

/**
 * Resolves the innermost list containing both ends of a selection.
 * @param {Editor} editor The editor instance.
 * @returns {{ node: ProseMirrorNode; pos: number } | undefined} The selected list and its document position.
 */
export function getSelectedList(editor: Editor): { node: ProseMirrorNode; pos: number } | undefined {
	const selection = editor.state.selection;
	const isList = (node: ProseMirrorNode) => node.type.name === 'orderedList' || node.type.name === 'bulletList';

	if (selection instanceof NodeSelection && isList(selection.node)) {
		return { node: selection.node, pos: selection.from };
	}

	const { $from, $to } = selection;
	const findList = ($pos: typeof $from) => {
		for (let depth = $pos.depth; depth > 0; depth--) {
			const node = $pos.node(depth);
			if (isList(node)) {
				return { node, pos: $pos.before(depth) };
			}
		}
		return undefined;
	};
	const from = findList($from);
	const to = findList($to);
	return from && from.pos === to?.pos ? from : undefined;
}
