import { html, customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';

@customElement('umb-dictionary-folder-workspace-editor')
export class UmbDictionaryFolderWorkspaceEditorElement extends UmbLitElement {
	override render() {
		return html`<umb-folder-workspace-editor></umb-folder-workspace-editor>`;
	}
}

export { UmbDictionaryFolderWorkspaceEditorElement as element };

declare global {
	interface HTMLElementTagNameMap {
		'umb-dictionary-folder-workspace-editor': UmbDictionaryFolderWorkspaceEditorElement;
	}
}
