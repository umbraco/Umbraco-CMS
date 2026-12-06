import { Decoration, DecorationSet, Extension, Plugin, PluginKey } from '../../externals.js';
import type { Editor, ProseMirrorNode } from '../../externals.js';

export type UmbImageSources = ReadonlyMap<string, string>;

const umbImageSourcesPluginKey = new PluginKey<UmbImageSources>('umbImageSources');

/**
 * Gets the key that identifies the source of a media image in the editor: the media it shows and the size it's shown at.
 * @param {ProseMirrorNode['attrs']} attrs - The attributes of the image node.
 * @returns {string | undefined} The key, or undefined when the image isn't a media item.
 */
export function umbGetImageSourceKey(attrs: ProseMirrorNode['attrs']): string | undefined {
	const udi = attrs['data-udi'];
	if (!udi) return undefined;
	return `${udi}|${attrs.width ?? ''}|${attrs.height ?? ''}`;
}

/**
 * Sets the sources shown for media images in the editor, keyed by {@link umbGetImageSourceKey}. The sources are only
 * shown: the document, and so the value of the editor, doesn't change.
 * @param {Editor} editor - The editor.
 * @param {UmbImageSources} sources - The sources to show.
 */
export function umbSetImageSources(editor: Editor, sources: UmbImageSources) {
	editor.view.dispatch(editor.state.tr.setMeta(umbImageSourcesPluginKey, sources));
}

/**
 * Gets the sources shown for media images in the editor.
 * @param {Editor} editor - The editor.
 * @returns {UmbImageSources} The sources, keyed by {@link umbGetImageSourceKey}.
 */
export function umbGetImageSources(editor: Editor): UmbImageSources {
	return umbImageSourcesPluginKey.getState(editor.state) ?? new Map();
}

/**
 * Shows media images with a source other than the one in the document, for example the file of the culture being
 * displayed for media whose file varies by culture.
 */
export const UmbImageSourcesExtension = Extension.create({
	name: 'umbImageSources',

	addProseMirrorPlugins() {
		return [
			new Plugin<UmbImageSources>({
				key: umbImageSourcesPluginKey,
				state: {
					init: () => new Map(),
					apply: (tr, sources) => tr.getMeta(umbImageSourcesPluginKey) ?? sources,
				},
				props: {
					decorations(state) {
						const sources = umbImageSourcesPluginKey.getState(state);
						if (!sources?.size) return null;

						const decorations: Array<Decoration> = [];
						state.doc.descendants((node, pos) => {
							if (node.type.name !== 'image') return true;
							const key = umbGetImageSourceKey(node.attrs);
							const src = key ? sources.get(key) : undefined;
							if (src) {
								decorations.push(Decoration.node(pos, pos + node.nodeSize, { src }));
							}
							return false;
						});
						return DecorationSet.create(state.doc, decorations);
					},
				},
			}),
		];
	},
});
