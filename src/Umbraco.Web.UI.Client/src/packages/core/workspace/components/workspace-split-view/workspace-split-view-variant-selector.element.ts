import type { UmbVariantDatasetWorkspaceContext } from '../../contexts/index.js';
import { UMB_WORKSPACE_SPLIT_VIEW_CONTEXT } from './workspace-split-view.context.js';
import {
	css,
	customElement,
	html,
	nothing,
	query,
	ref,
	state,
	type TemplateResult,
} from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { UmbTextStyles } from '@umbraco-cms/backoffice/style';
import { combineLatest } from '@umbraco-cms/backoffice/external/rxjs';
import { UmbVariantId } from '@umbraco-cms/backoffice/variant';
import { UmbDataPathVariantQuery, umbBindToValidation } from '@umbraco-cms/backoffice/validation';
import { UMB_PROPERTY_DATASET_CONTEXT, isNameablePropertyDatasetContext } from '@umbraco-cms/backoffice/property';
import { UUIInputEvent } from '@umbraco-cms/backoffice/external/uui';
import type {
	UmbEntityVariantModel,
	UmbEntityVariantOptionModel,
	UmbObjectWithVariantProperties,
} from '@umbraco-cms/backoffice/variant';
import type { UUIInputElement, UUIPopoverContainerElement } from '@umbraco-cms/backoffice/external/uui';
import { UMB_HINT_CONTEXT } from '@umbraco-cms/backoffice/hint';
import type { UmbHint, UmbVariantHint } from '@umbraco-cms/backoffice/hint';
import { createObservablePart, observeMultiple } from '@umbraco-cms/backoffice/observable-api';

@customElement('umb-workspace-split-view-variant-selector')
export class UmbWorkspaceSplitViewVariantSelectorElement<
	VariantOptionModelType extends UmbEntityVariantOptionModel<UmbEntityVariantModel> =
		UmbEntityVariantOptionModel<UmbEntityVariantModel>,
> extends UmbLitElement {
	@query('#popover')
	private _popoverElement?: UUIPopoverContainerElement;

	/**
	 * Variants the workspace holds value data for, regardless of whether a variant has been created for them yet.
	 * Populated by subclasses that know how to source value data; left `undefined` otherwise.
	 */
	@state()
	protected _variantsWithData?: Array<UmbVariantId>;

	@state()
	private _variantOptions: Array<VariantOptionModelType> = [];

	@state()
	private _cultureVariantOptions: Array<VariantOptionModelType> = [];

	@state()
	private _activeVariants: Array<UmbVariantId> = [];

	#splitViewContext?: typeof UMB_WORKSPACE_SPLIT_VIEW_CONTEXT.TYPE;
	#datasetContext?: typeof UMB_PROPERTY_DATASET_CONTEXT.TYPE;

	@state()
	private _name?: string;

	@state()
	private _activeVariant?: VariantOptionModelType;

	@state()
	private _variantId?: UmbVariantId;

	@state()
	private _variantSelectorOpen = false;

	@state()
	private _readOnlyCultures: Array<string | null> = [];

	@state()
	private _nameReadOnlyCultures: Array<string | null> = [];

	@state()
	private _variesByCulture = false;

	@state()
	private _variesBySegment = false;

	@state()
	private _expandedVariants: Array<UmbVariantId> = [];

	@state()
	private _labelDefault = '';

	/**
	 * Method to sort variants in the selector.
	 * Should be overwritten by actual implementation.
	 * @param {VariantOptionModelType} a - First variant option to compare
	 * @param {VariantOptionModelType} b - Second variant option to compare
	 * @returns {number} - Sorting value
	 */
	// eslint-disable-next-line @typescript-eslint/no-unused-vars
	protected _variantSorter = (a: VariantOptionModelType, b: VariantOptionModelType) => {
		return 0;
	};

	constructor() {
		super();

		this._labelDefault = this.localize.term('general_default');

		this.consumeContext(UMB_WORKSPACE_SPLIT_VIEW_CONTEXT, (instance) => {
			this.#splitViewContext = instance;

			const workspaceContext = this.#splitViewContext?.getWorkspaceContext();

			this._gotWorkspaceContext(workspaceContext);
			this.#observeVariants(workspaceContext);
			this.#observeActiveVariants(workspaceContext);
			this.#observeReadOnlyCultures(workspaceContext);
			this.#observeNameReadOnlyCultures(workspaceContext);
			this.#observeCurrentVariant();

			this.observe(
				workspaceContext?.variesBySegment,
				(value) => (this._variesBySegment = value ?? false),
				'umbObserveVariesBySegment',
			);

			this.observe(
				workspaceContext?.variesByCulture,
				(value) => (this._variesByCulture = value ?? false),
				'umbObserveVariesByCulture',
			);
		});

		this.consumeContext(UMB_PROPERTY_DATASET_CONTEXT, (instance) => {
			this.#datasetContext = instance;
			this.#observeDatasetContext();
			this.#observeCurrentVariant();
		});

		this.consumeContext(UMB_HINT_CONTEXT, (context) => {
			this.observe(
				context?.descendingHints(),
				(hints) => {
					this._hintMap.clear();
					hints?.forEach((hint) => {
						if (this.#isVariantHint(hint) && hint.variantId) {
							// Add the hint if there is no existing hint for this variantId or if the existing hint has a lower weight
							const existingHint = this._hintMap.get(hint.variantId.toString());
							if (!existingHint || existingHint.weight < hint.weight) {
								this._hintMap.set(hint.variantId.toString(), hint);
							}
						}
					});
					this.requestUpdate('_hintMap');
				},
				'umbObserveHints',
			);
		});
	}

	#isVariantHint(hint: UmbHint): hint is UmbVariantHint {
		return hint && 'variantId' in hint;
	}

	@state()
	private _hintMap = new Map<string, UmbVariantHint>();

	async #observeVariants(workspaceContext?: UmbVariantDatasetWorkspaceContext) {
		this.observe(
			workspaceContext?.variantOptions,
			(variantOptions) => {
				this._variantOptions = ((variantOptions ?? []) as VariantOptionModelType[]).sort(this._variantSorter);
				this._cultureVariantOptions = this._variantOptions.filter((variant) => variant.segment === null);
			},
			'_observeVariantOptions',
		);

		if (workspaceContext) {
			const moreThanOneOption = createObservablePart(
				workspaceContext.variantOptions,
				(options) => options && options.length > 1,
			);
			this.observe(
				observeMultiple([workspaceContext.variesByCulture, workspaceContext.variesBySegment, moreThanOneOption]),
				([variesByCulture, variesBySegment, moreThanOneOption]) => {
					if (variesByCulture === false && variesBySegment === true && moreThanOneOption) {
						this.#expandVariant(UmbVariantId.INVARIANT);
					}
				},
				'_observeExpandFirstVariantIfSegmentOnly',
			);
		} else {
			this.removeUmbControllerByAlias('_observeExpandFirstVariantIfSegmentOnly');
		}
	}

	async #observeActiveVariants(workspaceContext?: UmbVariantDatasetWorkspaceContext) {
		this.observe(
			workspaceContext?.splitView.activeVariantsInfo,
			(activeVariants) => {
				if (activeVariants) {
					this._activeVariants = activeVariants.map((variant) => UmbVariantId.Create(variant));
				}
			},
			'_observeActiveVariants',
		);
	}

	async #observeDatasetContext() {
		if (!this.#datasetContext) return;
		this.observe(
			this.#datasetContext.name,
			(name) => {
				this._name = name;
			},
			'_name',
		);
	}

	async #observeCurrentVariant() {
		if (!this.#datasetContext || !this.#splitViewContext) return;
		const workspaceContext =
			this.#splitViewContext.getWorkspaceContext() as unknown as UmbVariantDatasetWorkspaceContext;
		if (!workspaceContext) return;

		this._variantId = this.#datasetContext.getVariantId();

		this.observe(
			workspaceContext.variantOptions,
			(options) => {
				const option = options?.find(
					(option) => option.culture === this._variantId?.culture && option.segment === this._variantId?.segment,
				);
				this._activeVariant = option as VariantOptionModelType;
			},
			'umbObserveActiveVariant',
		);
	}

	#handleInput(event: UUIInputEvent) {
		if (event instanceof UUIInputEvent) {
			const target = event.composedPath()[0] as UUIInputElement;

			if (
				typeof target?.value === 'string' &&
				this.#datasetContext &&
				isNameablePropertyDatasetContext(this.#datasetContext)
			) {
				this.#datasetContext.setName(target.value);
			}
		}
	}

	#switchVariant(variant: VariantOptionModelType) {
		this._popoverElement?.hidePopover();
		this.#splitViewContext?.switchVariant(UmbVariantId.Create(variant));
	}

	#openSplitView(variant: VariantOptionModelType) {
		this._popoverElement?.hidePopover();
		this.#splitViewContext?.openSplitView(UmbVariantId.Create(variant));
	}

	#closeSplitView() {
		this.#splitViewContext?.closeSplitView();
	}

	#isVariantActive(variantId: UmbVariantId) {
		return this._activeVariants.find((activeVariantId) => activeVariantId.equal(variantId)) !== undefined;
	}

	#isCreated(variantOption: VariantOptionModelType) {
		// If we a variantOption then it is created in runtime data:
		if (variantOption.variant) {
			return true;
		}

		// Other wise check if we have runtime value data for this variant:
		return this._variantsWithData?.some((v) => v.compare(variantOption)) ?? false;
	}

	#isCreateMode(variantOption: VariantOptionModelType, variantId: UmbVariantId) {
		// Is this already created or is it active/in process to be created.
		return this.#isCreated(variantOption) || this.#isVariantActive(variantId);
	}

	/**
	 * Checks whether the workspace holds value data for a given segment of a given culture.
	 * A property that varies by segment but not by culture stores its values without a culture,
	 * so a culture-invariant entry counts as data for every culture.
	 * @param {UmbObjectWithVariantProperties} variant - The culture and segment to look for.
	 * @returns {boolean} True if the data holds a value for that culture and segment.
	 */
	protected _hasDataForSegment(variant: UmbObjectWithVariantProperties): boolean {
		return (
			this._variantsWithData?.some(
				(v) => (v.culture === variant.culture || v.culture === null) && v.segment === variant.segment,
			) ?? false
		);
	}

	#isSegmentCreateMode(variantId: UmbVariantId) {
		if (this._hasDataForSegment(variantId)) {
			return true;
		}
		// Is this already created or is it active/in process to be created.
		return this.#isVariantActive(variantId);
	}

	#selectorIsEnabled() {
		return this._variantOptions.length > 1;
	}

	#observeReadOnlyCultures(workspaceContext?: UmbVariantDatasetWorkspaceContext) {
		if (workspaceContext?.isWritableVariant) {
			this.observe(
				createObservablePart(workspaceContext.variantOptions, (options) =>
					options?.map((option) => UmbVariantId.Create(option)),
				),
				(variantIds) => {
					this.#observeWritableVariants(workspaceContext, variantIds);
				},
				'_observeReadOnlyCultures',
			);
		} else if (workspaceContext) {
			this.observe(
				workspaceContext.readOnlyGuard.isPermittedForObservableVariants(
					createObservablePart(workspaceContext.variantOptions, (options) =>
						options?.map((option) => UmbVariantId.Create(option)),
					),
				),
				(permitted: { variantId: UmbVariantId; permitted: boolean }[]) => {
					this._readOnlyCultures = permitted.filter((p) => p.permitted === true).map((p) => p.variantId.culture);
				},
				'_observeReadOnlyCultures',
			);
		} else {
			this._readOnlyCultures = [];
			this.removeUmbControllerByAlias('_observeReadOnlyCultures');
		}
	}

	#observeWritableVariants(
		workspaceContext: UmbVariantDatasetWorkspaceContext,
		variantIds: Array<UmbVariantId> | undefined,
	) {
		if (!variantIds || variantIds.length === 0) {
			this._readOnlyCultures = [];
			this.removeUmbControllerByAlias('_observeWritableVariants');
			return;
		}
		this.observe(
			combineLatest(variantIds.map((variantId) => workspaceContext.isWritableVariant!(variantId))),
			(writable) => {
				this._readOnlyCultures = variantIds
					.filter((_, index) => !writable[index])
					.map((variantId) => variantId.culture);
			},
			'_observeWritableVariants',
		);
	}

	#observeNameReadOnlyCultures(workspaceContext?: UmbVariantDatasetWorkspaceContext) {
		const nameWriteGuard = workspaceContext?.nameWriteGuard;
		if (workspaceContext && nameWriteGuard) {
			this.observe(
				// TODO: Revisit this code, rules are parsed into the observables, but not used, instead a get method is used. That is slightly odd [NL]
				observeMultiple([workspaceContext.variantOptions, nameWriteGuard.rules]),
				([variantOptions]) => {
					this._nameReadOnlyCultures = variantOptions?.length
						? variantOptions
								.map((option) => UmbVariantId.Create(option))
								.filter((variantId) => !nameWriteGuard.getIsPermittedForName(variantId))
								.map((variantId) => variantId.culture)
						: [];
				},
				'_observeNameWriteGuard',
			);
		} else {
			this._nameReadOnlyCultures = [];
			this.removeUmbControllerByAlias('_observeNameWriteGuard');
		}
	}

	#onPopoverToggle(event: ToggleEvent) {
		// TODO: This ignorer is just needed for JSON SCHEMA TO WORK, As its not updated with latest TS jet.
		// eslint-disable-next-line @typescript-eslint/ban-ts-comment
		// @ts-ignore
		this._variantSelectorOpen = event.newState === 'open';

		if (!this._popoverElement) return;

		// TODO: This ignorer is just needed for JSON SCHEMA TO WORK, As its not updated with latest TS jet.
		// eslint-disable-next-line @typescript-eslint/ban-ts-comment
		// @ts-ignore
		const isOpen = event.newState === 'open';
		if (!isOpen) return;

		const host = this.getBoundingClientRect();
		// TODO: Ideally this is kept updated while open, but for now we just set it once:
		this._popoverElement.style.width = `${host.width}px`;

		// If the active variant is a segment then we expend the culture variant when the selector is opened.
		if (this.#isSegmentVariantOption(this._activeVariant)) {
			const option = this._cultureVariantOptions.find((variant) => {
				return variant.culture === this._activeVariant?.culture && variant.segment === null;
			});

			if (!option) return;
			const variantId = UmbVariantId.Create(option);
			this.#expandVariant(variantId);
		}
	}

	/**
	 * Focuses the input element after a short delay to ensure it is rendered.
	 * This works better than the {umbFocus()} directive, which does not work in this context.
	 * @param {Element} element – The element to focus.
	 */
	#focusInput(element?: Element) {
		if (!element) return;

		setTimeout(async () => {
			await this.updateComplete;
			(element as UUIInputElement)?.focus();
		}, 200);
	}

	#isReadOnlyCulture(culture: string | null) {
		return this._readOnlyCultures.includes(culture);
	}

	#isNameReadOnlyCulture(culture: string | null) {
		return this._nameReadOnlyCultures.includes(culture);
	}

	#isSegmentVariantOption(variantOption: VariantOptionModelType | undefined) {
		return variantOption?.segment !== null;
	}

	#onVariantExpandClick(event: PointerEvent, variantId: UmbVariantId) {
		event.stopPropagation();
		this.#toggleVariantExpansion(variantId);
	}

	#expandVariant(variantId: UmbVariantId) {
		if (this.#isVariantExpanded(variantId)) return;
		this._expandedVariants = [...this._expandedVariants, variantId];
	}

	#toggleVariantExpansion(variantId: UmbVariantId) {
		this._expandedVariants = this.#isVariantExpanded(variantId)
			? this._expandedVariants.filter((expandedVariant) => expandedVariant.equal(variantId) === false)
			: [...this._expandedVariants, variantId];
	}

	#isVariantExpanded(variantId: UmbVariantId) {
		return this._expandedVariants.find((expandedVariant) => expandedVariant.equal(variantId)) !== undefined;
	}

	#getSegmentVariantOptionsForCulture(variantId: UmbVariantId): Array<VariantOptionModelType> {
		return this._variantOptions.filter((variant) => variant.culture === variantId.culture && variant.segment !== null);
	}

	override render() {
		if (!this._variantId) return nothing;

		let firstHintOnInactiveVariant: UmbVariantHint | undefined;

		if (this._activeVariant) {
			const hintsOrderedByWeight = Array.from(this._hintMap.values()).sort((a, b) => (b.weight || 0) - (a.weight || 0));
			firstHintOnInactiveVariant = hintsOrderedByWeight.find((hint) => {
				if (!hint.variantId) return false;
				return !hint.variantId.isInvariant() && this.#isVariantActive(hint.variantId) === false;
			});
		}

		return html`
			<uui-input
				id="name-input"
				data-mark="input:entity-name"
				placeholder=${this.localize.term('placeholders_entername')}
				label=${this.localize.term('placeholders_entername')}
				autocomplete="off"
				.value=${this.#getNameValue()}
				@input=${this.#handleInput}
				required
				?readonly=${this.#isReadOnlyCulture(this._activeVariant?.culture ?? null) ||
				this.#isNameReadOnlyCulture(this._activeVariant?.culture ?? null) ||
				this.#isSegmentVariantOption(this._activeVariant)}
				${umbBindToValidation(this, `$.variants[${UmbDataPathVariantQuery(this._variantId)}].name`, this._name ?? '')}
				${ref(this.#focusInput)}>
				${this.#selectorIsEnabled()
					? html`
							<uui-button
								id="toggle"
								compact
								slot="append"
								popovertarget="popover"
								title=${this.#getVariantSpecInfo(this._activeVariant)}
								label=${this._variantSelectorOpen
									? this.localize.term('buttons_closeVersionSelector')
									: this.localize.term('buttons_openVersionSelector')}>
								${this.#getVariantSpecInfo(this._activeVariant)}
								${this.#renderReadOnlyTag(this._activeVariant?.culture)}
								<uui-symbol-expand .open=${this._variantSelectorOpen}></uui-symbol-expand>
							</uui-button>
							${!this._variantSelectorOpen ? this.#renderVariantSelectorHintBadge(firstHintOnInactiveVariant) : nothing}
							${this._activeVariants.length > 1
								? html`
										<uui-button slot="append" compact id="variant-close" @click=${this.#closeSplitView}>
											<uui-icon name="remove"></uui-icon>
										</uui-button>
									`
								: nothing}
						`
					: html`<span id="read-only-tag" slot="append"> ${this.#renderReadOnlyTag(null)} </span>`}
			</uui-input>

			${this.#selectorIsEnabled()
				? html`
						<uui-popover-container id="popover" @beforetoggle=${this.#onPopoverToggle} placement="bottom-end">
							<div id="dropdown">
								<uui-scroll-container>
									${this._cultureVariantOptions.map((variant) => this.#renderCultureVariantOption(variant))}
								</uui-scroll-container>
							</div>
						</uui-popover-container>
					`
				: nothing}
		`;
	}

	#renderCultureVariantOption(variantOption: VariantOptionModelType) {
		const variantId = UmbVariantId.Create(variantOption);
		const isCreated = this.#isCreateMode(variantOption, variantId);
		// We cannot have authors navigating to Segments if the culture variant does not have a name, basically because we are missing good missing name feedback at this stage. [NL]
		const hasVariantName = !!variantOption.variant?.name;
		const subVariantOptions = this.#getSegmentVariantOptionsForCulture(variantId);
		const hint = this._hintMap.get(variantId.toString());
		const active = this.#isVariantActive(variantId);
		const isExpanded = this.#isVariantExpanded(variantId);
		let subHint: UmbVariantHint | undefined;
		if (!hint && !isExpanded) {
			// Loop through the sub variants to find a hint if the culture variant does not have one.
			for (const subVariant of subVariantOptions) {
				const subVariantId = UmbVariantId.Create(subVariant);
				const foundHint = this._hintMap.get(subVariantId.toString());
				if (foundHint) {
					subHint = foundHint;
					break;
				}
			}
		}

		return html`
			<div class="variant culture-variant ${active ? 'selected' : ''}">
				${this._variesBySegment && hasVariantName && subVariantOptions.length > 0
					? html`<div class="expand-area">
							${this.#renderExpandToggle(variantId)}${this.#renderSubHintBadge(!isExpanded ? subHint : undefined)}
						</div>`
					: nothing}

				<button
					class="switch-button ${!isCreated ? 'add-mode' : ''} ${this.#isReadOnlyCulture(variantId.culture)
						? 'readonly-mode'
						: ''}"
					@click=${() => this.#switchVariant(variantOption)}>
					${!isCreated ? html`<uui-icon class="add-icon" name="icon-add"></uui-icon>` : nothing}
					<div class="variant-info">
						<div class="variant-name">
							${this.#getVariantDisplayName(variantOption)}${this.#renderReadOnlyTag(variantId.culture)}
							${this.#renderHintBadge(!active ? hint : undefined)}
						</div>
						<div class="variant-details">
							<span>${this._renderVariantDetails(variantOption)}</span>
						</div>
					</div>
					<div class="specs-info">${this.#getVariantSpecInfo(variantOption)}</div>
				</button>
				${this.#renderSplitViewButton(variantOption)}
			</div>
			${isExpanded
				? html`${subVariantOptions.map((option) => this.#renderSegmentVariantOption(option, isCreated))}`
				: nothing}
		`;
	}

	#renderVariantSelectorHintBadge(hint?: UmbVariantHint) {
		if (!hint) return nothing;
		return html` <umb-badge slot="append" .color=${hint.color ?? 'default'} ?attention=${hint.color === 'invalid'}
			>${hint.text}</umb-badge
		>`;
	}

	#renderSubHintBadge(hint?: UmbVariantHint) {
		if (!hint) return nothing;
		return html` <umb-badge .color=${hint.color ?? 'default'} ?attention=${hint.color === 'invalid'}
			>${hint.text}</umb-badge
		>`;
	}

	#renderHintBadge(hint?: UmbVariantHint) {
		if (!hint) return nothing;
		return html` <umb-badge inline-mode .color=${hint.color ?? 'default'} ?attention=${hint.color === 'invalid'}
			>${hint.text}</umb-badge
		>`;
	}

	#renderExpandToggle(variantId: UmbVariantId) {
		return html`
			<uui-button @click=${(event: PointerEvent) => this.#onVariantExpandClick(event, variantId)} compact>
				<uui-symbol-expand .open=${this.#isVariantExpanded(variantId)}></uui-symbol-expand>
			</uui-button>
		`;
	}

	#renderSegmentVariantOption(variantOption: VariantOptionModelType, isCultureCreated?: boolean) {
		const variantId = UmbVariantId.Create(variantOption);
		const hint = this._hintMap.get(variantId.toString());
		const active = this.#isVariantActive(variantId);
		const isSegmentCreated = isCultureCreated && this.#isSegmentCreateMode(variantId);

		return html`
			<div class="variant segment-variant ${this.#isVariantActive(variantId) ? 'selected' : ''}">
				<button
					class="switch-button ${!isSegmentCreated ? 'add-mode' : ''} ${this.#isReadOnlyCulture(variantId.culture)
						? 'readonly-mode'
						: ''}"
					@click=${() => this.#switchVariant(variantOption)}>
					${!isSegmentCreated ? html`<uui-icon class="add-icon" name="icon-add"></uui-icon>` : nothing}
					<div class="variant-info">
						<div class="variant-name">
							${this.#getVariantDisplayName(variantOption)}${this.#renderReadOnlyTag(
								variantId.culture,
							)}${this.#renderHintBadge(!active ? hint : undefined)}
						</div>
						<div class="variant-details">
							<span>${this._renderVariantDetails(variantOption)}</span>
						</div>
					</div>
					<div class="specs-info">${this.#getVariantSpecInfo(variantOption)}</div>
				</button>
				${this.#renderSplitViewButton(variantOption)}
			</div>
		`;
	}

	#getNameValue() {
		// It is currently not possible to edit the name of a segment variant option. We render the name of the segment instead and set the input to readonly.
		const segmentName =
			this.#isSegmentVariantOption(this._activeVariant) && this._activeVariant?.segmentInfo?.name
				? this._activeVariant.segmentInfo.name
				: '';
		return segmentName !== '' ? segmentName : (this._name ?? '');
	}

	#getVariantDisplayName(variantOption: VariantOptionModelType) {
		if (this.#isSegmentVariantOption(variantOption)) {
			return variantOption?.segmentInfo?.name ?? this._labelDefault;
		}

		if (variantOption.variant?.name && variantOption.variant?.name.trim() !== '') {
			return variantOption.variant?.name;
		}

		return variantOption.language.name;
	}

	#getVariantSpecInfo(variantOption: VariantOptionModelType | undefined) {
		if (!variantOption) {
			return '';
		}

		// If we vary by culture and segment, we show both
		if (this._variesByCulture && this._variesBySegment) {
			return variantOption.segmentInfo
				? `${variantOption.language.name} - ${variantOption.segmentInfo.name}`
				: variantOption.language.name || this._labelDefault;
		}

		// If we vary by segment only, we only show the segment and show "Default" for the language
		if (!this._variesByCulture && this._variesBySegment) {
			return variantOption?.segmentInfo?.name ?? this._labelDefault;
		}

		return variantOption.language.name;
	}

	// eslint-disable-next-line @typescript-eslint/no-unused-vars
	protected _renderVariantDetails(variantOption: VariantOptionModelType): TemplateResult | typeof nothing {
		return nothing;
	}

	/**
	 * Extension point for reacting to when the workspsace context has been set.
	 * @param {UmbVariantDatasetWorkspaceContext | undefined} [workspaceContext] - workspace context
	 */
	// eslint-disable-next-line @typescript-eslint/no-unused-vars
	protected _gotWorkspaceContext(workspaceContext?: UmbVariantDatasetWorkspaceContext) {}

	#renderReadOnlyTag(culture?: string | null) {
		if (culture === undefined) return nothing;
		return this.#isReadOnlyCulture(culture)
			? html`<uui-tag look="secondary">${this.localize.term('general_readOnly')}</uui-tag>`
			: nothing;
	}

	#renderSplitViewButton(variant: VariantOptionModelType) {
		const variantId = UmbVariantId.Create(variant);
		return html`
			${this.#isVariantActive(variantId)
				? nothing
				: html`
						<uui-button
							class="split-view"
							label=${this.localize.term('content_openSplitViewForVariant', this.#getVariantSpecInfo(variant))}
							@click=${() => this.#openSplitView(variant)}>
							${this.localize.term('buttons_openInSplitView')}
						</uui-button>
					`}
		`;
	}

	static override styles = [
		UmbTextStyles,
		css`
			#name-input {
				width: 100%;
			}

			#toggle {
				white-space: nowrap;
			}

			#popover {
				translate: 1px; /* Fixes tiny alignment issue caused by border */
			}

			#dropdown {
				overflow: hidden;
				z-index: -1;
				background-color: var(--uui-combobox-popover-background-color, var(--uui-color-surface));
				border: 1px solid var(--uui-color-border);
				border-radius: var(--uui-border-radius);
				width: 100%;
				height: auto;
				box-sizing: border-box;
				box-shadow: var(--uui-shadow-depth-3);
			}

			#variant-close {
				white-space: nowrap;
			}

			#read-only-tag {
				white-space: nowrap;
				display: flex;
				align-items: center;
				justify-content: center;
			}

			uui-scroll-container {
				max-height: 50dvh;
			}

			.variant {
				position: relative;
				display: flex;
				border-top: 1px solid var(--uui-color-divider-standalone);
			}

			.expand-area {
				position: relative;
				display: block;
				width: var(--uui-size-12);
				align-items: center;
				justify-content: center;
			}

			.expand-area uui-button {
				height: 100%;
				width: 100%;
			}

			uui-symbol-expand {
				background: none;
			}

			.variant:hover > .split-view,
			.variant:focus > .split-view,
			.variant:focus-within > .split-view {
				display: flex;
			}

			.variant:nth-last-of-type(1) {
				margin-bottom: 0;
			}

			.variant.selected:before {
				background-color: var(--uui-color-current);
				border-start-end-radius: 4px;
				border-end-end-radius: 4px;
				bottom: 8px;
				content: '';
				inset-inline-start: 0;
				pointer-events: none;
				position: absolute;
				top: 8px;
				width: 4px;
				z-index: 1;
			}

			.switch-button {
				display: flex;
				align-items: center;
				border: none;
				background: transparent;
				color: var(--uui-color-current-contrast);
				padding: var(--uui-size-space-2) var(--uui-size-space-6);
				font-weight: bold;
				width: 100%;
				text-align: start;
				font-size: 14px;
				cursor: pointer;
			}

			.expand-area + .switch-button {
				padding-inline-start: var(--uui-size-space-1);
			}

			.switch-button:hover {
				background: var(--uui-color-surface-emphasis);
				color: var(--uui-color-interactive-emphasis);
			}
			.switch-button .variant-info {
				flex-grow: 1;
			}

			.switch-button .variant-details {
				color: var(--uui-color-text-alt);
				font-size: var(--uui-type-small-size);
				font-weight: normal;
			}
			.switch-button .variant-details {
				color: var(--uui-color-text-alt);
				font-size: var(--uui-type-small-size);
				font-weight: normal;
			}
			.switch-button.add-mode .variant-details {
				color: var(--uui-palette-dusty-grey-dark);
			}

			.switch-button .specs-info {
				color: var(--uui-color-text-alt);
				font-size: var(--uui-type-small-size);
				font-weight: normal;
			}
			.switch-button.add-mode .specs-info {
				color: var(--uui-palette-dusty-grey-dark);
			}

			.switch-button i {
				font-weight: normal;
			}

			.switch-button.add-mode {
				position: relative;
				color: var(--uui-palette-dusty-grey-dark);
				padding-inline-start: var(--uui-size-space-4);
			}

			.segment-variant > .switch-button {
				padding-inline-start: var(--uui-size-space-6);
			}
			.segment-variant > .switch-button:not(.add-mode) {
				padding-inline-start: var(--uui-size-16);
			}

			.switch-button.add-mode:after {
				border: 1px dashed var(--uui-color-divider-standalone);
				bottom: 0;
				content: '';
				left: 0;
				margin: 2px;
				pointer-events: none;
				position: absolute;
				right: 0;
				top: 0;
				z-index: 1;
			}

			.switch-button .variant-name {
				margin-bottom: var(--uui-size-space-1);
			}

			.switch-button.readonly-mode .variant-name {
				margin-bottom: calc(var(--uui-size-space-1) * -1);
			}

			.add-icon {
				font-size: var(--uui-type-small-size);
				width: var(--uui-size-space-4);
				margin-inline-end: var(--uui-size-space-4);
			}

			.split-view {
				position: absolute;
				top: 0;
				inset-inline-end: 0;
				bottom: 1px;
				display: none;
				background-color: var(--uui-color-surface);
				font-size: var(--uui-type-small-size);
				font-weight: 700;
			}

			umb-badge {
				z-index: 2;
			}
		`,
	];
}

declare global {
	interface HTMLElementTagNameMap {
		'umb-workspace-split-view-variant-selector': UmbWorkspaceSplitViewVariantSelectorElement;
	}
}
