import type { UmbCodeEditorController } from '../code-editor.controller.js';
import {
	type CodeEditorConstructorOptions,
	CodeEditorTheme,
	UmbCodeEditorLoadedEvent,
	type CodeEditorLanguage,
	type CodeEditorSearchOptions,
	type UmbCodeEditorHost,
	type UmbCodeEditorRange,
} from '../models/index.js';
import { shadowCaretRangeFromPoint } from './shadow-caret-range-from-point.function.js';
import { UMB_THEME_CONTEXT } from '@umbraco-cms/backoffice/themes';
import type { PropertyValues, Ref } from '@umbraco-cms/backoffice/external/lit';
import {
	createRef,
	css,
	customElement,
	html,
	property,
	ref,
	state,
	unsafeCSS,
	when,
} from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';

/**
 * A custom element that renders a code editor. Code editor is based on the Monaco Editor library.
 * The element will listen to the theme context and update the theme accordingly.
 * Parts of the monaco Api is exposed through the `editor` property. You can access the monaco editor instance through `editor.monacoEditor`.
 * @element umb-code-editor
 * @class UmbCodeEditorElement
 * @augments {UmbLitElement}
 * @implements {UmbCodeEditorHost}
 * @fires input - Fired when the value of the editor changes.
 * @fires change - Fired when the entire model of editor is replaced.
 * @fires loaded - Fired when the editor is loaded and ready to use.
 */
@customElement('umb-code-editor')
export class UmbCodeEditorElement extends UmbLitElement implements UmbCodeEditorHost {
	#containerRef: Ref<HTMLElement> = createRef();

	get container() {
		if (!this.#containerRef?.value) throw new Error('Container not found');
		return this.#containerRef!.value;
	}

	#editor?: UmbCodeEditorController;

	get editor() {
		return this.#editor;
	}

	/**
	 * Theme of the editor. Default is light. Element will listen to the theme context and update the theme accordingly.
	 * @type {CodeEditorTheme}
	 * @memberof UmbCodeEditorElement
	 */
	@property()
	theme: CodeEditorTheme = CodeEditorTheme.Light;

	/**
	 * Language of the editor. Default is javascript.
	 * @type {CodeEditorLanguage}
	 * @memberof UmbCodeEditorElement
	 */
	@property()
	language: CodeEditorLanguage = 'javascript';

	/**
	 * Label of the editor. Default is 'Code Editor'.
	 * @memberof UmbCodeEditorElement
	 */
	@property()
	label?: string;

	//TODO - this should be called a value
	#code = '';

	/**
	 * Value of the editor. Default is empty string.
	 * @readonly
	 * @memberof UmbCodeEditorElement
	 */
	@property()
	get code() {
		return this.#code;
	}

	set code(value: string) {
		const oldValue = this.#code;
		this.#code = value;
		if (this.#editor) {
			this.#editor.value = value;
		}
		this.requestUpdate('code', oldValue);
	}

	/**
	 * Whether the editor is readonly.
	 * @memberof UmbCodeEditorElement
	 */
	@property({ type: Boolean, attribute: 'readonly' })
	readonly = false;

	/**
	 * Whether to show line numbers.
	 * @memberof UmbCodeEditorElement
	 */
	@property({ type: Boolean, attribute: 'disable-line-numbers' })
	disableLineNumbers = false;

	/**
	 * Whether to show minimap.
	 * @memberof UmbCodeEditorElement
	 */
	@property({ type: Boolean, attribute: 'disable-minimap' })
	disableMinimap = false;

	/**
	 * Whether to enable word wrap. Default is false.
	 * @memberof UmbCodeEditorElement
	 */
	@property({ type: Boolean, attribute: 'word-wrap' })
	wordWrap = false;

	/**
	 * Whether to enable auto-height mode where the editor grows to fit content.
	 * @memberof UmbCodeEditorElement
	 */
	@property({ type: Boolean, attribute: 'auto-height' })
	autoHeight = false;

	/**
	 * Whether to enable folding. Default is true.
	 * @memberof UmbCodeEditorElement
	 */
	@property({ type: Boolean, attribute: 'disable-folding' })
	disableFolding = false;

	@state()
	private _loading = true;

	@state()
	private _styles?: string;

	constructor() {
		super();

		this.consumeContext(UMB_THEME_CONTEXT, (instance) => {
			this.observe(
				instance?.theme,
				(themeAlias) => {
					this.#themeAlias = themeAlias;
					this.#updateTheme();
				},
				'_observeTheme',
			);
			this.observe(
				instance?.colorScheme,
				(colorScheme) => {
					this.#colorScheme = colorScheme;
					this.#updateTheme();
				},
				'_observeColorScheme',
			);
		});
	}

	#controllerClass?: typeof UmbCodeEditorController;

	override connectedCallback() {
		super.connectedCallback();
		if (this.#controllerClass && !this.#editor) {
			this.#createEditor();
		}
	}

	override async firstUpdated() {
		const { styles } = await import('@umbraco-cms/backoffice/external/monaco-editor');
		this._styles = styles;

		const { UmbCodeEditorController } = await import('../code-editor.controller.js');
		this.#controllerClass = UmbCodeEditorController;

		// Without this, Monaco measures characters from the left and mirrors clicks in right-to-left text (#24023).
		if ('caretPositionFromPoint' in document) {
			const shadowRoot = this.shadowRoot!;
			Object.assign(shadowRoot, {
				caretRangeFromPoint: (x: number, y: number) => shadowCaretRangeFromPoint(shadowRoot, x, y),
			});
		}

		// Removed while loading: the container is gone, so connectedCallback creates the editor instead.
		if (this.isConnected) {
			this.#createEditor();
		}
	}

	#createEditor() {
		this.#editor = new this.#controllerClass!(this, this.#constructorOptions());

		if (this.autoHeight) {
			this.#setupAutoHeight();
		}

		this._loading = false;
		this.dispatchEvent(new UmbCodeEditorLoadedEvent());
	}

	#setupAutoHeight() {
		const monacoEditor = this.#editor?.monacoEditor;
		if (!monacoEditor) return;

		monacoEditor.onDidContentSizeChange((e) => {
			if (e.contentHeightChanged) {
				const contentHeight = monacoEditor.getContentHeight();
				this.container.style.height = `${contentHeight}px`;
				monacoEditor.layout();
			}
		});

		// Set initial height
		const contentHeight = monacoEditor.getContentHeight();
		this.container.style.height = `${contentHeight}px`;
		monacoEditor.layout();
	}

	protected override updated(_changedProperties: PropertyValues<this>): void {
		if (
			_changedProperties.has('theme') ||
			_changedProperties.has('language') ||
			_changedProperties.has('disableLineNumbers') ||
			_changedProperties.has('disableMinimap') ||
			_changedProperties.has('wordWrap') ||
			_changedProperties.has('readonly') ||
			_changedProperties.has('code') ||
			_changedProperties.has('label') ||
			_changedProperties.has('autoHeight') ||
			_changedProperties.has('disableFolding')
		) {
			this.#editor?.updateOptions(this.#constructorOptions());
		}
	}

	#constructorOptions(): CodeEditorConstructorOptions {
		return {
			language: this.language,
			theme: this.theme,
			ariaLabel: this.label ?? this.localize.term('codeEditor_label'),
			lineNumbers: !this.disableLineNumbers,
			minimap: !this.disableMinimap,
			wordWrap: this.wordWrap ? 'on' : 'off',
			readOnly: this.readonly,
			folding: !this.disableFolding,
			autoHeight: this.autoHeight,
			value: this.code,
		};
	}

	#themeAlias?: string;
	#colorScheme?: string;

	#updateTheme() {
		// A bit hacky, but it works for now: [NL]
		if (this.#themeAlias === 'umb-high-contrast-theme') {
			this.theme = CodeEditorTheme.HighContrastLight;
			return;
		}
		this.theme = this.#colorScheme === 'dark' ? CodeEditorTheme.Dark : CodeEditorTheme.Light;
	}

	/**
	 * Inserts text at the current cursor position.
	 * @param {string} text The text to insert.
	 * @memberof UmbCodeEditorElement
	 */
	insert(text: string) {
		this.#editor?.insert(text);
	}

	/**
	 * Finds all occurrence of the given string or matches the given regular expression.
	 * @param {string} text The string or pattern to search for.
	 * @param {CodeEditorSearchOptions} searchOptions The options to use when searching.
	 * @returns {(UmbCodeEditorRange[] | undefined)} The ranges of the found matches.
	 * @memberof UmbCodeEditorElement
	 */
	find(
		text: string,
		searchOptions: CodeEditorSearchOptions = <CodeEditorSearchOptions>{},
	): UmbCodeEditorRange[] | undefined {
		return this.#editor?.find(text, searchOptions);
	}

	override render() {
		return html`
			${this.#renderStyles()}
			${when(this._loading, () => html`<div id="loader-container"><uui-loader></uui-loader></div>`)}
			<div id="editor-container" dir="ltr" ${ref(this.#containerRef)}></div>
		`;
	}

	#renderStyles() {
		if (!this._styles) return;
		return html`
			<style>
				${unsafeCSS(this._styles)}
			</style>
		`;
	}

	static override styles = [
		css`
			:host {
				display: block;
				overflow: hidden;
			}

			#loader-container {
				display: grid;
				place-items: center;
				min-height: calc(100dvh - 260px);
			}

			#editor-container {
				width: var(--editor-width);
				height: var(--editor-height, 100%);

				--vscode-scrollbar-shadow: #dddddd;
				--vscode-scrollbarSlider-background: var(--uui-color-disabled-contrast);
				--vscode-scrollbarSlider-hoverBackground: rgba(100, 100, 100, 0.7);
				--vscode-scrollbarSlider-activeBackground: rgba(0, 0, 0, 0.6);

				/* a hacky workaround this issue: https://github.com/microsoft/monaco-editor/issues/3217
			   should probably be removed when the issue is fixed */
				.view-lines {
					font-feature-settings: revert !important;
				}
			}
		`,
	];
}

declare global {
	interface HTMLElementTagNameMap {
		'umb-code-editor': UmbCodeEditorElement;
	}
}
