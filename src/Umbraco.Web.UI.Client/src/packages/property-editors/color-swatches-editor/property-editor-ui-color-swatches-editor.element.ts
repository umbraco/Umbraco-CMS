import { html, customElement, property } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import type { UmbMultipleColorPickerInputElement } from '@umbraco-cms/backoffice/components';
import type {
	UmbPropertyEditorConfigCollection,
	UmbPropertyEditorUiElement,
} from '@umbraco-cms/backoffice/property-editor';
import type { UmbSwatchDetails } from '@umbraco-cms/backoffice/models';
import { UmbChangeEvent } from '@umbraco-cms/backoffice/event';

/**
 * @element umb-property-editor-ui-color-swatches-editor
 */
@customElement('umb-property-editor-ui-color-swatches-editor')
export class UmbPropertyEditorUIColorSwatchesEditorElement extends UmbLitElement implements UmbPropertyEditorUiElement {
	@property({ type: Array })
	value: Array<UmbSwatchDetails> = [];

	public config?: UmbPropertyEditorConfigCollection;

	#onChange(event: CustomEvent & { target: UmbMultipleColorPickerInputElement }) {
		this.value = event.target.items;
		this.dispatchEvent(new UmbChangeEvent());
	}

	override render() {
		// Label inputs are always shown so every colour can have an accessible name.
		// Whether labels are displayed to editors is configured separately, and applied by the color picker property editor.
		return html`
			<umb-multiple-color-picker-input
				.items=${this.value}
				showLabels
				@change=${this.#onChange}></umb-multiple-color-picker-input>
		`;
	}
}

export default UmbPropertyEditorUIColorSwatchesEditorElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-property-editor-ui-color-swatches-editor': UmbPropertyEditorUIColorSwatchesEditorElement;
	}
}
