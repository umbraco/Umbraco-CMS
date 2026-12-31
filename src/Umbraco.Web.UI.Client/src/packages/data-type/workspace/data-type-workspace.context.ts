import type { UmbDataTypeDetailModel, UmbDataTypePropertyValueModel } from '../types.js';
import { UMB_DATA_TYPE_DETAIL_REPOSITORY_ALIAS, UMB_DATA_TYPE_ENTITY_TYPE } from '../constants.js';
import { UMB_DATA_TYPE_FOLDER_ENTITY_TYPE } from '../entity.js';
import { UMB_DATA_TYPE_ROOT_WORKSPACE_PATH, UMB_EDIT_DATA_TYPE_WORKSPACE_PATH_PATTERN } from '../paths.js';
import { UMB_EDIT_DATA_TYPE_FOLDER_WORKSPACE_PATH_PATTERN } from '../tree/folder/workspace/paths.js';
import type { UmbDataTypeDetailRepository } from '../repository/index.js';
import { UMB_DATA_TYPE_PERMISSION_CREATE, UMB_DATA_TYPE_PERMISSION_UPDATE } from '../permissions/constants.js';
import { UmbDataTypeWorkspaceEditorElement } from './data-type-workspace-editor.element.js';
import { UMB_DATA_TYPE_WORKSPACE_ALIAS } from './constants.js';
import { UmbDataTypeSchemaConfigConverterController } from './data-type-schema-config-converter.controller.js';
import type { UmbPropertyDatasetContext } from '@umbraco-cms/backoffice/property';
import type {
	UmbInvariantDatasetWorkspaceContext,
	UmbRoutableWorkspaceContext,
} from '@umbraco-cms/backoffice/workspace';
import {
	UmbInvariantWorkspacePropertyDatasetContext,
	UmbWorkspaceIsNewRedirectController,
	UmbEntityNamedDetailWorkspaceContextBase,
	UmbEntityDetailWorkspacePermissionBridgeController,
} from '@umbraco-cms/backoffice/workspace';
import { appendToFrozenArray, UmbArrayState, UmbStringState } from '@umbraco-cms/backoffice/observable-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import type { UmbEntityModel } from '@umbraco-cms/backoffice/entity';
import type {
	PropertyEditorSettingsDefaultData,
	PropertyEditorSettingsProperty,
} from '@umbraco-cms/backoffice/property-editor';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import type { ManifestPropertyEditorDataSource } from '@umbraco-cms/backoffice/property-editor-data-source';
import { UmbValidationCleanUpByUniqueManager } from '@umbraco-cms/backoffice/validation';

type EntityType = UmbDataTypeDetailModel;

/**
 * @class UmbDataTypeWorkspaceContext
 * @description - Context for handling data type workspace
 * There is two overall code flows to be aware about:
 *
 * propertyEditorUiAlias is observed
 * loads propertyEditorUi manifest
 * then the propertyEditorSchemaAlias is set to what the UI is configured for.
 *
 * propertyEditorSchemaAlias is observed
 * loads the propertyEditorSchema manifest
 * if no UI is defined then the propertyEditorSchema manifest default ui is set for the propertyEditorUiAlias.
 *
 * This supports two cases:
 * - when editing an existing data type that only has a schema alias set, then it gets the UI set.
 * - a new property editor ui is picked for a data-type, uses the data-type configuration to set the schema, if such is configured for the Property Editor UI. (The user picks the UI via the UI, the schema comes from the UI that the user picked, we store both on the data-type)
 */
export class UmbDataTypeWorkspaceContext
	extends UmbEntityNamedDetailWorkspaceContextBase<EntityType, UmbDataTypeDetailRepository>
	implements UmbInvariantDatasetWorkspaceContext, UmbRoutableWorkspaceContext
{
	readonly propertyEditorUiAlias = this._data.createObservablePartOfCurrent((data) => data?.editorUiAlias);
	readonly propertyEditorSchemaAlias = this._data.createObservablePartOfCurrent((data) => data?.editorAlias);
	readonly propertyEditorDataSourceAlias = this._data.createObservablePartOfCurrent(
		(data) => data?.editorDataSourceAlias,
	);

	readonly values = this._data.createObservablePartOfCurrent((data) => data?.values);
	async getValues() {
		return this._data.getCurrent()?.values;
	}

	#properties = new UmbArrayState<PropertyEditorSettingsProperty>([], (x) => x.alias).sortBy(
		(a, b) => (a.weight || 0) - (b.weight || 0),
	);
	readonly properties = this.#properties.asObservable();
	readonly #propertyAliases = this.#properties.asObservablePart((x) => x.map((y) => y.alias));

	#propertyEditorSchemaSettingsDefaultData: Array<PropertyEditorSettingsDefaultData> = [];
	#propertyEditorUISettingsDefaultData: Array<PropertyEditorSettingsDefaultData> = [];
	#propertyEditorDataSourceSettingsDefaultData: Array<PropertyEditorSettingsDefaultData> = [];

	#propertyEditorSchemaSettingsProperties: Array<PropertyEditorSettingsProperty> = [];
	#propertyEditorUISettingsProperties: Array<PropertyEditorSettingsProperty> = [];
	#propertyEditorDataSourceSettingsProperties: Array<PropertyEditorSettingsProperty> = [];

	#propertyEditorSchemaConfigDefaultUIAlias: string | null = null;

	#settingsDefaultData?: Array<PropertyEditorSettingsDefaultData>;

	#propertyEditorUiIcon = new UmbStringState<string | null>(null);
	readonly propertyEditorUiIcon = this.#propertyEditorUiIcon.asObservable();

	#propertyEditorUiName = new UmbStringState<string | null>(null);
	readonly propertyEditorUiName = this.#propertyEditorUiName.asObservable();

	// The property editor schema and settings as saved, so the settings can be converted when the data type moves to
	// another property editor schema, or restored when it moves back.
	#savedEditorAlias?: string;
	#savedValues: Array<UmbDataTypePropertyValueModel> = [];

	// The property editor schema the current settings were made for.
	#valuesEditorAlias?: string;

	#schemaConfigConverter = new UmbDataTypeSchemaConfigConverterController(this);

	constructor(host: UmbControllerHost) {
		super(host, {
			workspaceAlias: UMB_DATA_TYPE_WORKSPACE_ALIAS,
			entityType: UMB_DATA_TYPE_ENTITY_TYPE,
			detailRepositoryAlias: UMB_DATA_TYPE_DETAIL_REPOSITORY_ALIAS,
		});

		new UmbEntityDetailWorkspacePermissionBridgeController(this, {
			create: UMB_DATA_TYPE_PERMISSION_CREATE,
			update: UMB_DATA_TYPE_PERMISSION_UPDATE,
		});

		this.#observePropertyEditorSchemaAlias();
		this.#observePropertyEditorUIAlias();
		this.#observePropertyEditorDataSourceAlias();

		// Clean up validation messages for config properties that are no longer part of the Property
		// Editor UI's schema, e.g. when the user switches to a different Property Editor UI. [NL]
		new UmbValidationCleanUpByUniqueManager(
			this,
			this.validationContext,
			'$.values',
			this.#propertyAliases,
			(queryParams) => queryParams.alias,
		);

		this.routes.setRoutes([
			{
				path: 'create/parent/:entityType/:parentUnique',
				component: UmbDataTypeWorkspaceEditorElement,
				setup: async (_component, info) => {
					const parentEntityType = info.match.params.entityType;
					const parentUnique = info.match.params.parentUnique === 'null' ? null : info.match.params.parentUnique;
					await this.createScaffold({ parent: { entityType: parentEntityType, unique: parentUnique } });

					new UmbWorkspaceIsNewRedirectController(
						this,
						this,
						this.getHostElement().shadowRoot!.querySelector('umb-router-slot')!,
					);
				},
			},
			{
				path: 'edit/:unique',
				component: UmbDataTypeWorkspaceEditorElement,
				setup: (_component, info) => {
					const unique = info.match.params.unique;
					this.load(unique);
				},
			},
		]);
	}

	protected override _getNavigationParentItemPath(entity: UmbEntityModel | undefined): string | undefined {
		if (!entity?.unique) return UMB_DATA_TYPE_ROOT_WORKSPACE_PATH;
		if (entity.entityType === UMB_DATA_TYPE_FOLDER_ENTITY_TYPE) {
			return UMB_EDIT_DATA_TYPE_FOLDER_WORKSPACE_PATH_PATTERN.generateAbsolute({ unique: entity.unique });
		}
		return UMB_EDIT_DATA_TYPE_WORKSPACE_PATH_PATTERN.generateAbsolute({ unique: entity.unique });
	}

	override resetState() {
		super.resetState();
		this.#propertyEditorSchemaSettingsProperties = [];
		this.#propertyEditorUISettingsProperties = [];
		this.#propertyEditorSchemaSettingsDefaultData = [];
		this.#propertyEditorUISettingsDefaultData = [];
		this.#propertyEditorDataSourceSettingsProperties = [];
		this.#propertyEditorDataSourceSettingsDefaultData = [];
		this.#settingsDefaultData = undefined;
		this.#rememberSavedSettings(undefined);
		this.#mergeConfigProperties();
	}

	protected override async _processIncomingData(data: EntityType): Promise<EntityType> {
		const processedData = await super._processIncomingData(data);
		this.#rememberSavedSettings(processedData);
		return processedData;
	}

	protected override async _create(currentData: EntityType, parent: UmbEntityModel) {
		await super._create(currentData, parent);
		this.#rememberSavedSettings(this._data.getPersisted());
	}

	protected override async _update(currentData: EntityType) {
		await super._update(currentData);
		this.#rememberSavedSettings(this._data.getPersisted());
	}

	#rememberSavedSettings(data: EntityType | undefined) {
		this.#savedEditorAlias = data?.editorAlias;
		this.#savedValues = data?.values ?? [];
		this.#valuesEditorAlias = data?.editorAlias;
	}

	// Hold the last set property editor ui alias, so we know when it changes, so we can reset values. [NL]
	#lastPropertyEditorUIAlias?: string | null;

	#observePropertyEditorUIAlias() {
		this.observe(
			this.propertyEditorUiAlias,
			async (propertyEditorUiAlias) => {
				this.#propertyEditorUISettingsProperties = [];
				this.#propertyEditorUISettingsDefaultData = [];

				// we only want to react on the change if the alias is set or null. When it is undefined something is still loading
				if (propertyEditorUiAlias === undefined) return;

				this.#observePropertyEditorUIManifest(propertyEditorUiAlias);
			},
			'editorUiAlias',
		);
	}

	#observePropertyEditorSchemaAlias() {
		return this.observe(
			this.propertyEditorSchemaAlias,
			(propertyEditorSchemaAlias) => {
				this.#propertyEditorSchemaSettingsProperties = [];
				this.#propertyEditorSchemaSettingsDefaultData = [];
				this.#observePropertyEditorSchemaManifest(propertyEditorSchemaAlias);
			},
			'schemaAlias',
		);
	}

	#observePropertyEditorDataSourceAlias() {
		return this.observe(
			this.propertyEditorDataSourceAlias,
			(propertyEditorDataSourceAlias) => {
				this.#propertyEditorDataSourceSettingsProperties = [];
				this.#propertyEditorDataSourceSettingsDefaultData = [];
				this.#observePropertyEditorDataSourceManifest(propertyEditorDataSourceAlias);
			},
			'dataSourceAlias',
		);
	}

	#observePropertyEditorSchemaManifest(propertyEditorSchemaAlias?: string) {
		if (!propertyEditorSchemaAlias) {
			this.removeUmbControllerByAlias('schema');
			return;
		}
		this.observe(
			propertyEditorSchemaAlias
				? umbExtensionsRegistry.byTypeAndAlias('propertyEditorSchema', propertyEditorSchemaAlias)
				: undefined,
			(manifest) => {
				// Maps properties to have a weight, so they can be sorted
				this.#propertyEditorSchemaSettingsProperties = (manifest?.meta.settings?.properties ?? []).map((x, i) => ({
					...x,
					weight: x.weight ?? i,
				}));
				this.#propertyEditorSchemaSettingsDefaultData = manifest?.meta.settings?.defaultData || [];
				this.#propertyEditorSchemaConfigDefaultUIAlias = manifest?.meta.defaultPropertyEditorUiAlias || null;
				if (this.#propertyEditorSchemaConfigDefaultUIAlias && this.getPropertyEditorUiAlias() === null) {
					// Fallback to the default property editor ui for this property editor schema.
					this.setPropertyEditorUiAlias(this.#propertyEditorSchemaConfigDefaultUIAlias);
				}
				this.#mergeConfigProperties();
			},
			'schema',
		);
	}

	#observePropertyEditorUIManifest(propertyEditorUIAlias: string | null) {
		if (!propertyEditorUIAlias) {
			this.removeUmbControllerByAlias('editorUi');
			return;
		}
		this.observe(
			umbExtensionsRegistry.byTypeAndAlias('propertyEditorUi', propertyEditorUIAlias),
			(manifest) => {
				this.#propertyEditorUiIcon.setValue(manifest?.meta.icon || null);
				this.#propertyEditorUiName.setValue(manifest?.meta?.label || manifest?.name || null);

				// Maps properties to have a weight, so they can be sorted, notice UI properties have a +1000 weight compared to schema properties.
				this.#propertyEditorUISettingsProperties = (manifest?.meta.settings?.properties ?? []).map((x, i) => ({
					...x,
					weight: x.weight ?? 1000 + i,
				}));
				this.#propertyEditorUISettingsDefaultData = manifest?.meta.settings?.defaultData || [];
				const manifestPropertyEditorSchemaAlias = manifest?.meta.propertyEditorSchemaAlias;
				if (manifestPropertyEditorSchemaAlias) {
					this.setPropertyEditorSchemaAlias(manifestPropertyEditorSchemaAlias);
				}
				this.#mergeConfigProperties();
			},
			'editorUi',
		);
	}

	#observePropertyEditorDataSourceManifest(propertyEditorDataSourceAlias: string | null | undefined) {
		if (!propertyEditorDataSourceAlias) {
			this.removeUmbControllerByAlias('dataSource');
			this.#mergeConfigProperties();
			return;
		}
		this.observe(
			umbExtensionsRegistry.byAlias<ManifestPropertyEditorDataSource>(propertyEditorDataSourceAlias),
			(manifest) => {
				// Maps properties to have a weight, so they can be sorted, notice data source properties have a +2000 weight compared to schema properties.
				this.#propertyEditorDataSourceSettingsProperties = (manifest?.meta.settings?.properties ?? []).map((x, i) => ({
					...x,
					weight: x.weight ?? 2000 + i,
				}));
				this.#propertyEditorDataSourceSettingsDefaultData = manifest?.meta.settings?.defaultData || [];
				this.#mergeConfigProperties();
			},
			'dataSource',
		);
	}

	#mergeConfigProperties() {
		const settings = [
			this.#propertyEditorSchemaSettingsProperties,
			this.#propertyEditorUISettingsProperties,
			this.#propertyEditorDataSourceSettingsProperties,
		].filter((x) => Array.isArray(x) && x.length > 0);

		const mergedSettings = settings.flat();

		// check if there is alias duplicates:
		const aliasSet = new Set<string>();
		for (const setting of mergedSettings) {
			if (aliasSet.has(setting.alias)) {
				console.error(`There is a duplicate alias "${setting.alias}" in the Property Editor configuration.`);
				continue;
			}
			aliasSet.add(setting.alias);
		}

		if (mergedSettings) {
			this.#properties.setValue(mergedSettings);

			// If new or if the alias was changed then set default values. This 'complexity' to prevent setting default data when initialized [NL]
			const previousPropertyEditorUIAlias = this.#lastPropertyEditorUIAlias;
			this.#lastPropertyEditorUIAlias = this.getPropertyEditorUiAlias();
			if (
				this.getIsNew() ||
				(previousPropertyEditorUIAlias && previousPropertyEditorUIAlias !== this.#lastPropertyEditorUIAlias)
			) {
				this.#transferConfigDefaultData();
			}
		}
	}

	#transferConfigDefaultData() {
		if (
			!this.#propertyEditorSchemaSettingsDefaultData ||
			!this.#propertyEditorUISettingsDefaultData ||
			!this.#propertyEditorDataSourceSettingsDefaultData
		)
			return;

		const data = this._data.getCurrent();
		if (!data) return;

		// Settings changed before the first move away from the saved property editor schema are the ones to convert.
		if (this.#valuesEditorAlias === this.#savedEditorAlias) {
			this.#savedValues = data.values ?? [];
		}

		const fromSchemaAlias = this.#savedEditorAlias;
		const toSchemaAlias = data.editorAlias;
		if (
			fromSchemaAlias &&
			toSchemaAlias &&
			fromSchemaAlias !== toSchemaAlias &&
			this.#schemaConfigConverter.hasConverter(fromSchemaAlias, toSchemaAlias)
		) {
			void this.#transferConvertedConfig(fromSchemaAlias, toSchemaAlias, this.#savedValues);
			return;
		}

		// Moving back to the saved property editor schema restores the saved settings.
		this.#applyConfigDefaultData(
			toSchemaAlias,
			toSchemaAlias === this.#savedEditorAlias ? this.#savedValues : (data.values ?? []),
		);
	}

	async #transferConvertedConfig(
		fromSchemaAlias: string,
		toSchemaAlias: string,
		savedValues: Array<UmbDataTypePropertyValueModel>,
	) {
		const convertedValues = await this.#schemaConfigConverter.convert(fromSchemaAlias, toSchemaAlias, savedValues);

		// A later change of property editor supersedes this conversion.
		if (this.getPropertyEditorSchemaAlias() !== toSchemaAlias) return;

		this.#applyConfigDefaultData(toSchemaAlias, [
			...convertedValues.map(({ alias, value }) => ({ alias, value })),
			...savedValues,
		]);
	}

	#applyConfigDefaultData(editorAlias: string | undefined, existingValues: Array<UmbDataTypePropertyValueModel>) {
		// We are going to transfer the default data from the schema and the UI (the UI can override the schema data).
		// Let us figure out which editors are alike from the inherited data, so we can keep that data around and only transfer the data that is not
		// inherited from the previous data type.
		this.#settingsDefaultData = [
			...this.#propertyEditorSchemaSettingsDefaultData,
			...this.#propertyEditorUISettingsDefaultData,
			...this.#propertyEditorDataSourceSettingsDefaultData,
		] satisfies Array<UmbDataTypePropertyValueModel>;

		const values: Array<UmbDataTypePropertyValueModel> = [];

		// We want to keep the existing data, if it is not in the default data, and if it is in the default data, then we want to keep the default data.
		for (const property of this.#properties.getValue()) {
			// We are matching on the alias, as we assume that the alias is unique for the data type.
			const existingData = existingValues.find((x) => x.alias === property.alias);
			if (existingData) {
				values.push(existingData);
				continue;
			}

			// If the data is not in the existing data, then we want to add the default data if it exists.
			const existingDefaultData = this.#settingsDefaultData.find((x) => x.alias === property.alias);
			if (existingDefaultData) {
				values.push(existingDefaultData);
			}
		}

		this._data.updatePersisted({ values });
		this._data.updateCurrent({ values });
		this.#valuesEditorAlias = editorAlias;
	}

	public getPropertyDefaultValue(alias: string) {
		return this.#settingsDefaultData?.find((x) => x.alias === alias)?.value;
	}

	createPropertyDatasetContext(host: UmbControllerHost): UmbPropertyDatasetContext {
		return new UmbInvariantWorkspacePropertyDatasetContext(host, this);
	}

	getPropertyEditorSchemaAlias() {
		return this._data.getCurrent()?.editorAlias;
	}

	setPropertyEditorSchemaAlias(alias?: string) {
		this._data.updateCurrent({ editorAlias: alias });
	}

	getPropertyEditorUiAlias() {
		return this._data.getCurrent()?.editorUiAlias;
	}

	setPropertyEditorUiAlias(alias?: string) {
		this._data.updateCurrent({ editorUiAlias: alias });
	}

	getPropertyEditorDataSourceAlias() {
		return this._data.getCurrent()?.editorDataSourceAlias;
	}

	setPropertyEditorDataSourceAlias(alias?: string) {
		this._data.updateCurrent({ editorDataSourceAlias: alias });
	}

	/**
	 * @function propertyValueByAlias
	 * @param {string} propertyAlias - The alias of the property to get the value of.
	 * @returns {Promise<Observable<ReturnType | undefined> | undefined>} An Observable of the property value.
	 * @description Get an Observable for the value of this property.
	 */
	async propertyValueByAlias<ReturnType = unknown>(propertyAlias: string) {
		await this._getDataPromise;
		return this._data.createObservablePartOfCurrent(
			(data) => data?.values?.find((x) => x.alias === propertyAlias)?.value as ReturnType,
		);
	}

	getPropertyValue<ReturnType = unknown>(propertyAlias: string) {
		return (
			(this._data.getCurrent()?.values?.find((x) => x.alias === propertyAlias)?.value as ReturnType) ??
			(this.getPropertyDefaultValue(propertyAlias) as ReturnType)
		);
	}

	// TODO: its not called a property in the model, but we do consider this way in our front-end
	async setPropertyValue(alias: string, value: unknown) {
		await this._getDataPromise;
		const entry = { alias: alias, value: value };

		const currentData = this._data.getCurrent();
		if (currentData) {
			// TODO: make a partial update method for array of data, (idea/concept, use if this case is getting common)
			const newDataSet = appendToFrozenArray(currentData.values || [], entry, (x) => x.alias);
			this._data.updateCurrent({ values: newDataSet });
		}
	}

	public override destroy(): void {
		this.#properties.destroy();
		this.#propertyEditorUiIcon.destroy();
		this.#propertyEditorUiName.destroy();
		super.destroy();
	}
}

export { UmbDataTypeWorkspaceContext as api };
