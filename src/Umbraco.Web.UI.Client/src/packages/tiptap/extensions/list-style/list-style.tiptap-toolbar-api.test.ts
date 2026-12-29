import { BulletList, Document, Editor, ListItem, OrderedList, Paragraph, Text } from '../../externals.js';
import { HtmlStyleAttribute } from '../html-attr-style/html-attr-style.tiptap-extension.js';
import type { ManifestTiptapToolbarExtensionMenuKind } from '../types.js';
import UmbTiptapToolbarListStyleExtensionApi from './list-style.tiptap-toolbar-api.js';
import { expect } from '@open-wc/testing';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { customElement } from '@umbraco-cms/backoffice/external/lit';

@customElement('umb-test-list-style-host')
class UmbTestListStyleHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

describe('UmbTiptapToolbarListStyleExtensionApi', () => {
	let host: UmbTestListStyleHostElement;
	let editor: Editor;
	let api: UmbTiptapToolbarListStyleExtensionApi;

	const selectType = (alias: string) => {
		api.manifest = {
			type: 'tiptapToolbarExtension',
			kind: 'menu',
			alias: 'Test.ListStyles',
			name: 'List styles',
			meta: { alias, icon: 'icon-ordered-list', label: 'List styles' },
		} satisfies ManifestTiptapToolbarExtensionMenuKind;
	};

	const selectInnerList = (html: string) => {
		editor.commands.setContent(html);
		editor.commands.setTextSelection(12);
	};

	const getHtml = () => {
		const element = document.createElement('div');
		element.innerHTML = editor.getHTML();
		return element;
	};

	beforeEach(() => {
		host = new UmbTestListStyleHostElement();
		document.body.appendChild(host);
		editor = new Editor({
			element: host,
			extensions: [
				Document,
				Paragraph,
				Text,
				OrderedList,
				BulletList,
				ListItem,
				HtmlStyleAttribute.configure({ types: ['orderedList', 'bulletList'] }),
			],
		});
		api = new UmbTiptapToolbarListStyleExtensionApi(host);
		selectType('orderedListStyles');
	});

	afterEach(() => {
		api.destroy();
		editor.destroy();
		host.remove();
	});

	it('changes only the innermost ordered list and preserves other styles and numbering', () => {
		selectInnerList(
			'<ol start="3"><li><p>Outer</p><ol start="7" style="color: red"><li><p>Inner</p></li></ol></li></ol>',
		);
		const item = { label: 'Lower Roman', data: 'lower-roman' };
		api.execute(editor, item);
		const outer = getHtml().querySelector('ol');
		const inner = outer?.querySelector('ol');
		expect(outer?.style.listStyleType).to.equal('');
		expect(outer?.start).to.equal(3);
		expect(inner?.style.listStyleType).to.equal('lower-roman');
		expect(inner?.style.color).to.equal('red');
		expect(inner?.start).to.equal(7);
		expect(api.isActive(editor, item)).to.equal(true);

		editor.commands.setContent(editor.getHTML());
		editor.commands.setTextSelection(12);
		expect(api.isActive(editor, item)).to.equal(true);
		api.execute(editor, { label: 'Default', data: '' });
		expect(getHtml().querySelector('ol ol')?.getAttribute('style')).to.equal('color: red;');
	});

	it('changes a bullet style without affecting its ordered parent', () => {
		selectType('bulletListStyles');
		selectInnerList('<ol><li><p>Outer</p><ul><li><p>Inner</p></li></ul></li></ol>');
		api.execute(editor, { label: 'Square', data: 'square' });
		expect(getHtml().querySelector('ol')?.style.listStyleType).to.equal('');
		expect(getHtml().querySelector('ul')?.style.listStyleType).to.equal('square');
	});

	it('does not apply a style to a different list type or a selection outside a list', () => {
		selectInnerList('<ol><li><p>Outer</p><ul><li><p>Inner</p></li></ul></li></ol>');
		const original = editor.getHTML();
		expect(api.isDisabled(editor)).to.equal(true);
		api.execute(editor, { label: 'Lower Alpha', data: 'lower-alpha' });
		expect(editor.getHTML()).to.equal(original);

		editor.commands.setContent('<p>Outside</p>');
		expect(api.isDisabled(editor)).to.equal(true);
	});

	it('ignores unsupported styles and selections spanning list boundaries', () => {
		selectInnerList('<ol><li><p>Outer</p><ol><li><p>Inner</p></li></ol></li></ol>');
		const original = editor.getHTML();
		api.execute(editor, { label: 'Invalid', data: 'square' });
		expect(editor.getHTML()).to.equal(original);
		editor.commands.setTextSelection({ from: 3, to: 12 });
		expect(api.isDisabled(editor)).to.equal(true);
		api.execute(editor, { label: 'Lower Alpha', data: 'lower-alpha' });
		expect(editor.getHTML()).to.equal(original);
	});
});
