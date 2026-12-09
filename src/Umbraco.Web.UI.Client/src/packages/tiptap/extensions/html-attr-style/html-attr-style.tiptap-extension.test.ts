import { Document, Editor, Extension, Paragraph, Text } from '../../externals.js';
import { HtmlStyleAttribute } from './html-attr-style.tiptap-extension.js';
import { expect } from '@open-wc/testing';
import type { Extensions } from '../../externals.js';

const ColorOwner = Extension.create({
	name: 'colorOwner',
	addGlobalAttributes() {
		return [
			{
				types: ['paragraph'],
				attributes: {
					ownedColor: {
						default: null,
						parseHTML: (element) => (element.style.color === 'red' ? 'red' : null),
						renderHTML: (attributes) => (attributes.ownedColor === 'red' ? { style: 'color: red' } : {}),
					},
				},
			},
		];
	},
});

describe('html-attr-style.tiptap-extension', () => {
	let editor: Editor;
	let host: HTMLDivElement;

	const createEditor = (...extensions: Extensions) => {
		editor = new Editor({
			element: host,
			extensions: [Document, Paragraph, Text, ...extensions, HtmlStyleAttribute.configure({ types: ['paragraph'] })],
		});
	};

	beforeEach(() => {
		host = document.createElement('div');
		document.body.appendChild(host);
	});

	afterEach(() => {
		editor.destroy();
		host.remove();
	});

	it('leaves a style property that another attribute owns out of the raw style attribute', () => {
		createEditor(ColorOwner);
		editor.commands.setContent('<p style="color: red">x</p>');
		editor.commands.selectAll();
		editor.commands.updateAttributes('paragraph', { ownedColor: null });

		expect(editor.getHTML()).to.equal('<p>x</p>');
	});

	it('keeps style properties that no other attribute owns', () => {
		createEditor(ColorOwner);
		editor.commands.setContent('<p style="color: red; margin: 0px">x</p>');
		editor.commands.selectAll();
		editor.commands.updateAttributes('paragraph', { ownedColor: null });

		expect(editor.getHTML()).to.equal('<p style="margin: 0px;">x</p>');
	});

	it('keeps a style property whose value the owning attribute does not accept', () => {
		createEditor(ColorOwner);
		editor.commands.setContent('<p style="color: blue">x</p>');

		expect(editor.getHTML()).to.equal('<p style="color: blue;">x</p>');
	});

	it('keeps a style property when no other attribute owns it', () => {
		createEditor();
		editor.commands.setContent('<p style="color: red">x</p>');

		expect(editor.getHTML()).to.equal('<p style="color: red;">x</p>');
	});
});
