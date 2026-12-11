import { Document, Editor, Paragraph, Text, TextAlign } from '../../externals.js';
import { HtmlStyleAttribute } from '../html-attr-style/html-attr-style.tiptap-extension.js';
import { expect } from '@open-wc/testing';

describe('text-align.tiptap-extension', () => {
	let editor: Editor;
	let host: HTMLDivElement;

	const createEditor = (content?: string) =>
		new Editor({
			element: host,
			content,
			extensions: [
				Document,
				Paragraph,
				Text,
				TextAlign.configure({ types: ['paragraph'] }),
				HtmlStyleAttribute.configure({ types: ['paragraph'] }),
			],
		});

	beforeEach(() => {
		host = document.createElement('div');
		document.body.appendChild(host);
		editor = createEditor();
	});

	afterEach(() => {
		editor.destroy();
		host.remove();
	});

	it('removes text alignment that was set in the editor', () => {
		editor.commands.setContent('<p>x</p>');
		editor.commands.setTextAlign('left');
		editor.commands.unsetTextAlign();

		expect(editor.getHTML()).to.equal('<p>x</p>');
	});

	it('removes text alignment from content loaded with an inline style', () => {
		editor.commands.setContent('<p style="text-align: left">x</p>');
		editor.commands.selectAll();
		editor.commands.unsetTextAlign();

		expect(editor.getHTML()).to.equal('<p>x</p>');
	});

	it('removes text alignment from content passed to the editor constructor', () => {
		editor.destroy();
		editor = createEditor('<p style="text-align: left">x</p>');
		editor.commands.selectAll();
		editor.commands.unsetTextAlign();

		expect(editor.getHTML()).to.equal('<p>x</p>');
	});

	it('changes text alignment of content loaded with an inline style', () => {
		editor.commands.setContent('<p style="text-align: left">x</p>');
		editor.commands.selectAll();
		editor.commands.setTextAlign('center');

		expect(editor.getHTML()).to.equal('<p style="text-align: center;">x</p>');
	});
});
