import type {
	UmbPropertyValueDiffContentLineModel,
	UmbPropertyValueDiffEntryKind,
	UmbPropertyValueDiffEntryModel,
	UmbPropertyValueDiffLabelModel,
	UmbPropertyValueDiffModel,
	UmbPropertyValueDiffPositionModel,
	UmbPropertyValueDiffPropertyModel,
	UmbPropertyValueTextDiffModel,
} from '../../property-value-diff/types.js';
import { css, customElement, html, nothing, property, repeat } from '@umbraco-cms/backoffice/external/lit';
import type { TemplateResult } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';
import type { UmbDiffChange } from '@umbraco-cms/backoffice/utils';

// How many characters of unchanged text are kept on each side of a change when a long unchanged run is shortened.
const CONTEXT = 60;
// The length from which an unchanged run is shortened: shorter runs are shown whole.
const MIN_CONDENSED_LENGTH = CONTEXT * 3;

/**
 * Shows a comparison made by a `propertyValueDiff`: marked up text, or a list of the parts that changed.
 */
@customElement('umb-property-value-diff')
export class UmbPropertyValueDiffElement extends UmbLitElement {
	@property({ attribute: false })
	diff?: UmbPropertyValueDiffModel;

	override render() {
		return this.#renderDiff(this.diff);
	}

	#renderDiff(diff: UmbPropertyValueDiffModel | undefined): TemplateResult | typeof nothing {
		if (!diff) return nothing;
		if (diff.type === 'text') return this.#renderText(diff);
		if (!diff.entries.length && !diff.properties?.length) {
			return html`<span class="note">${this.localize.term('propertyValueDiff_noChanges')}</span>`;
		}
		return html`${diff.properties?.length ? this.#renderProperties(diff.properties) : nothing}
		${diff.entries.length
			? html`<ul class="entries" aria-label=${this.localize.term('propertyValueDiff_changes')}>
					${repeat(
						diff.entries,
						(entry) => entry.key,
						(entry) => this.#renderEntry(entry),
					)}
				</ul>`
			: nothing}`;
	}

	#renderText(diff: UmbPropertyValueTextDiffModel) {
		const changes = diff.changed ? condense(diff.changes) : diff.changes;
		return html`${diff.formattingOnly
				? html`<span class="note">${this.localize.term('propertyValueDiff_formattingOnly')}</span> `
				: nothing}<span class="text"
				>${changes.map((part) =>
					part.added ? this.#renderAdded(part.value) : part.removed ? this.#renderRemoved(part.value) : part.value,
				)}</span
			>`;
	}

	// Added and removed text is marked by more than its colour, and named for screen readers, which mostly do not
	// announce <ins> and <del>.
	#renderAdded(text: string) {
		return html`<span class="visually-hidden">${this.localize.term('propertyValueDiff_addedText')}</span
			><ins>${text}</ins>`;
	}

	#renderRemoved(text: string) {
		return html`<span class="visually-hidden">${this.localize.term('propertyValueDiff_removedText')}</span
			><del>${text}</del>`;
	}

	#renderProperties(properties: Array<UmbPropertyValueDiffPropertyModel>) {
		return html`<dl class="properties">
			${properties.map(
				(property) =>
					html`<dt>${property.label}</dt>
						<dd>${this.#renderDiff(property.diff)}</dd>`,
			)}
		</dl>`;
	}

	#renderEntry(entry: UmbPropertyValueDiffEntryModel) {
		return html`<li class="entry ${entry.kind}">
			<div class="heading">
				<span class="kind">${this.localize.term(`propertyValueDiff_kind_${entry.kind}`)}</span>
				${entry.path.map(
					(part) =>
						html`<span class="crumb">${this.#renderLabel(part, false)}</span
							><span class="sep" aria-hidden="true">›</span>`,
				)}
				<strong>${this.#renderLabel(entry.label)}</strong>
				${entry.descendants
					? html`<span class="note">${this.localize.term('propertyValueDiff_descendants', entry.descendants)}</span>`
					: nothing}
			</div>
			${entry.move
				? html`<div class="move">
						${this.localize.term(
							'propertyValueDiff_moved',
							this.#positionText(entry.move.from),
							this.#positionText(entry.move.to),
						)}
					</div>`
				: nothing}
			${entry.properties.length ? this.#renderProperties(entry.properties) : nothing}
			${entry.content?.length ? this.#renderContent(entry.content, entry.kind) : nothing}
		</li>`;
	}

	#renderContent(lines: Array<UmbPropertyValueDiffContentLineModel>, kind: UmbPropertyValueDiffEntryKind) {
		return html`<div class="content">
			${lines.map(
				(line) =>
					html`<div class="line" style="--depth: ${line.depth}">
						${'part' in line
							? html`<span class="sep" aria-hidden="true">▸</span> ${this.#renderLabel(line.part)}`
							: html`<span class="field">${line.label}</span> ${kind === 'removed'
										? this.#renderRemoved(line.text)
										: this.#renderAdded(line.text)}`}
					</div>`,
			)}
		</div>`;
	}

	#renderLabel(label: UmbPropertyValueDiffLabelModel, withExcerpt = true) {
		const main = label.markdown
			? html`<umb-ufm-render inline .markdown=${label.markdown} .value=${label.value}></umb-ufm-render>`
			: label.name;
		return html`${main}${withExcerpt && label.excerpt
			? html` <span class="excerpt">“${label.excerpt}”</span>`
			: nothing}${label.id ? html` <code class="id">${label.id}</code>` : nothing}`;
	}

	#positionText(position: UmbPropertyValueDiffPositionModel): string {
		const where = [position.parent?.name, position.container].filter((x) => !!x).join(' › ');
		const at = this.localize.term('propertyValueDiff_position', position.index + 1, position.total);
		return where ? `${where}, ${at}` : at;
	}

	static override styles = [
		UmbTextStyles,
		css`
			:host {
				display: block;
			}
			.text {
				white-space: pre-wrap;
				overflow-wrap: anywhere;
			}
			ins {
				text-decoration: underline;
				background-color: color-mix(in srgb, var(--uui-color-positive) 30%, transparent);
			}
			del {
				text-decoration: line-through;
				background-color: color-mix(in srgb, var(--uui-color-danger) 30%, transparent);
			}
			.visually-hidden {
				position: absolute;
				width: 1px;
				height: 1px;
				overflow: hidden;
				clip-path: inset(50%);
				white-space: nowrap;
			}
			.note,
			.excerpt,
			.id,
			.move,
			.sep {
				color: var(--uui-color-text-alt);
			}
			.id {
				font-size: var(--uui-type-small-size);
			}
			.entries {
				list-style: none;
				margin: 0;
				padding: 0;
				display: flex;
				flex-direction: column;
				gap: var(--uui-size-space-4);
			}
			.properties + .entries {
				margin-top: var(--uui-size-space-4);
			}
			.entry + .entry {
				border-top: 1px solid var(--uui-color-divider);
				padding-top: var(--uui-size-space-4);
			}
			.heading {
				display: flex;
				flex-wrap: wrap;
				align-items: baseline;
				gap: var(--uui-size-space-2);
			}
			.kind {
				font-size: var(--uui-type-small-size);
				font-weight: 700;
				text-transform: uppercase;
				letter-spacing: 0.04em;
			}
			.move {
				margin-top: var(--uui-size-space-1);
			}
			.properties {
				display: grid;
				grid-template-columns: minmax(8em, max-content) 1fr;
				gap: var(--uui-size-space-1) var(--uui-size-space-4);
				margin: var(--uui-size-space-2) 0 0;
			}
			dt {
				font-weight: 700;
			}
			dd {
				margin: 0;
				min-width: 0;
			}
			.content {
				margin-top: var(--uui-size-space-2);
			}
			.line {
				padding-left: calc(var(--depth) * var(--uui-size-space-5));
				overflow-wrap: anywhere;
			}
			.line ins,
			.line del {
				white-space: pre-wrap;
			}
			.field {
				font-weight: 700;
				margin-right: var(--uui-size-space-2);
			}
		`,
	];
}

/**
 * Shortens the long unchanged runs between changes to the characters next to each change.
 * @param {Array<UmbDiffChange>} changes - The comparison, holding at least one change.
 * @returns {Array<UmbDiffChange>} The comparison, shortened.
 */
function condense(changes: Array<UmbDiffChange>): Array<UmbDiffChange> {
	return changes.map((part, index) => {
		if (part.added || part.removed || part.value.length <= MIN_CONDENSED_LENGTH) return part;
		const isFirst = index === 0;
		const isLast = index === changes.length - 1;
		if (isFirst && isLast) return part;
		const head = isFirst ? '' : part.value.slice(0, CONTEXT);
		const tail = isLast ? '' : part.value.slice(-CONTEXT);
		return { ...part, value: [head, '…', tail].filter((x) => x).join(' ') };
	});
}

export default UmbPropertyValueDiffElement;

declare global {
	interface HTMLElementTagNameMap {
		'umb-property-value-diff': UmbPropertyValueDiffElement;
	}
}
