import type { UmbExportDictionaryModalData, UmbExportDictionaryModalValue } from './export-dictionary-modal.token.js';
import { html, customElement, query } from '@umbraco-cms/backoffice/external/lit';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';
import { UmbModalBaseElement } from '@umbraco-cms/backoffice/modal';

@customElement('umb-export-dictionary-modal')
export class UmbExportDictionaryModalElement extends UmbModalBaseElement<
	UmbExportDictionaryModalData,
	UmbExportDictionaryModalValue
> {
	@query('#form')
	private _form!: HTMLFormElement;

	#handleClose() {
		this.modalContext?.reject();
	}

	#submitForm() {
		this._form?.requestSubmit();
	}

	async #handleSubmit(e: SubmitEvent) {
		e.preventDefault();

		const form = e.target as HTMLFormElement;
		if (!form) return;

		const formData = new FormData(form);

		this.value = { includeChildren: (formData.get('includeDescendants') as string) === 'on' };
		this.modalContext?.submit();
	}

	override render() {
		return html` <umb-body-layout headline=${this.localize.term('actions_export')}>
			<uui-form>
				<form id="form" name="form" @submit=${this.#handleSubmit}>
					<uui-form-layout-item>
						<uui-label for="includeDescendants" slot="label"
							>${this.localize.term('defaultdialogs_includeDescendants')}</uui-label
						>
						<uui-toggle
							id="includeDescendants"
							name="includeDescendants"
							aria-label=${this.localize.term('defaultdialogs_includeDescendants')}></uui-toggle>
					</uui-form-layout-item>
				</form>
			</uui-form>
			<uui-button
				slot="actions"
				type="button"
				label=${this.localize.term('general_cancel')}
				look="secondary"
				@click=${this.#handleClose}></uui-button>
			<uui-button
				slot="actions"
				type="button"
				label=${this.localize.term('actions_export')}
				look="primary"
				@click=${this.#submitForm}></uui-button>
		</umb-body-layout>`;
	}

	static override styles = [UmbTextStyles];
}

export default UmbExportDictionaryModalElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-export-dictionary-modal': UmbExportDictionaryModalElement;
	}
}
