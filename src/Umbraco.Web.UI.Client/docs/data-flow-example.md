# Detail Data Flow Example

[← Umbraco Backoffice](../CLAUDE.md) | [← Monorepo Root](../../../CLAUDE.md)

A worked example of the [data flow chain](./data-flow.md#the-data-flow-chain) for a **detail** entity, one layer at a time. For the concepts behind each layer, see [Data Flow](./data-flow.md); for repository categories and naming, see [Repositories](./repositories.md). To scaffold a repository, use the `general-create-repository` skill; to scaffold a workspace, use the `general-create-workspace` skill.

---

A generic example showing the structural pattern for each layer. Replace `MyEntity` with the actual entity name. When implementing, find an existing entity in the codebase that is similar to your task and follow its patterns.

## 1. Domain Model

```typescript
export interface UmbMyEntityDetailModel {
	entityType: string;
	unique: string;
	name: string;
	// ... domain-specific properties
}
```

## 2. Data Source

Implements the data source interface for the domain. Responsible for calling the generated API client and mapping between server types and the domain model.

```typescript
import type { UmbMyEntityDetailModel } from '../../types.js';
import { UMB_MY_ENTITY_ENTITY_TYPE } from '../../entity.js';
import { UmbId } from '@umbraco-cms/backoffice/id';
import type { UmbDetailDataSource } from '@umbraco-cms/backoffice/repository';
import { MyEntityService } from '@umbraco-cms/backoffice/external/backend-api';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { tryExecute } from '@umbraco-cms/backoffice/resources';

export class UmbMyEntityDetailServerDataSource implements UmbDetailDataSource<UmbMyEntityDetailModel> {
	#host: UmbControllerHost;

	constructor(host: UmbControllerHost) {
		this.#host = host;
	}

	async createScaffold(preset: Partial<UmbMyEntityDetailModel> = {}) {
		const data: UmbMyEntityDetailModel = {
			entityType: UMB_MY_ENTITY_ENTITY_TYPE,
			unique: UmbId.new(),
			name: '',
			// ... defaults for domain-specific properties
			...preset,
		};
		return { data };
	}

	async read(unique: string) {
		if (!unique) throw new Error('Unique is missing');

		const { data, error } = await tryExecute(
			this.#host,
			MyEntityService.getMyEntityById({ path: { id: unique } }),
		);

		if (error || !data) {
			return { error };
		}

		// Map: server response → domain model
		const model: UmbMyEntityDetailModel = {
			entityType: UMB_MY_ENTITY_ENTITY_TYPE,
			unique: data.id,
			name: data.name ?? '',
			// ... map domain-specific properties
		};

		return { data: model };
	}

	async create(model: UmbMyEntityDetailModel) {
		if (!model) throw new Error('Model is missing');

		// Map: domain model → server request
		const body = {
			id: model.unique,
			name: model.name,
			// ... map domain-specific properties
		};

		const { data, error } = await tryExecute(
			this.#host,
			MyEntityService.postMyEntity({ body }),
		);

		if (data) {
			return this.read(data as never);
		}
		return { error };
	}

	async update(model: UmbMyEntityDetailModel) {
		if (!model.unique) throw new Error('Unique is missing');

		const body = {
			name: model.name,
			// ... map domain-specific properties
		};

		const { error } = await tryExecute(
			this.#host,
			MyEntityService.putMyEntityById({ path: { id: model.unique }, body }),
		);

		if (!error) {
			return this.read(model.unique);
		}
		return { error };
	}

	async delete(unique: string) {
		if (!unique) throw new Error('Unique is missing');

		return tryExecute(
			this.#host,
			MyEntityService.deleteMyEntityById({ path: { id: unique } }),
		);
	}
}
```

**Key pattern:** The data source is the only layer that knows about server API types. It maps in both directions — server → domain on reads, domain → server on writes.

## 3. Store

```typescript
import type { UmbMyEntityDetailModel } from '../../types.js';
import { UmbContextToken } from '@umbraco-cms/backoffice/context-api';
import { UmbDetailStoreBase } from '@umbraco-cms/backoffice/store';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';

export class UmbMyEntityDetailStore extends UmbDetailStoreBase<UmbMyEntityDetailModel> {
	constructor(host: UmbControllerHost) {
		super(host, UMB_MY_ENTITY_DETAIL_STORE_CONTEXT);
	}
}

export const UMB_MY_ENTITY_DETAIL_STORE_CONTEXT = new UmbContextToken<UmbMyEntityDetailStore>(
	'UmbMyEntityDetailStore',
);
```

## 4. Repository

Wires data source + store together. The base class handles all CRUD orchestration.

```typescript
import type { UmbMyEntityDetailModel } from '../../types.js';
import { UmbMyEntityDetailServerDataSource } from './my-entity-detail.server.data-source.js';
import { UMB_MY_ENTITY_DETAIL_STORE_CONTEXT } from './my-entity-detail.store.js';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';
import { UmbDetailRepositoryBase } from '@umbraco-cms/backoffice/repository';

export class UmbMyEntityDetailRepository extends UmbDetailRepositoryBase<UmbMyEntityDetailModel> {
	constructor(host: UmbControllerHost) {
		super(host, UmbMyEntityDetailServerDataSource, UMB_MY_ENTITY_DETAIL_STORE_CONTEXT);
	}
}

export { UmbMyEntityDetailRepository as api };
```

## 5. Workspace Context

Manages entity lifecycle and exposes observable state for elements.

```typescript
import { UMB_MY_ENTITY_DETAIL_REPOSITORY_ALIAS } from '../repository/index.js';
import { UMB_MY_ENTITY_ENTITY_TYPE, UMB_MY_ENTITY_WORKSPACE_ALIAS } from '../../entity.js';
import type { UmbMyEntityDetailModel } from '../types.js';
import { UmbEntityNamedDetailWorkspaceContextBase } from '@umbraco-cms/backoffice/workspace';
import type { UmbControllerHost } from '@umbraco-cms/backoffice/controller-api';

export class UmbMyEntityWorkspaceContext
	extends UmbEntityNamedDetailWorkspaceContextBase<UmbMyEntityDetailModel>
{
	// Derived observables — only emit when the specific property changes
	readonly myProperty = this._data.createObservablePartOfCurrent((data) => data?.myProperty);

	constructor(host: UmbControllerHost) {
		super(host, {
			workspaceAlias: UMB_MY_ENTITY_WORKSPACE_ALIAS,
			entityType: UMB_MY_ENTITY_ENTITY_TYPE,
			detailRepositoryAlias: UMB_MY_ENTITY_DETAIL_REPOSITORY_ALIAS,
		});
	}

	// Setters mutate the current data — triggers observable updates
	setMyProperty(value: string) {
		this._data.updateCurrent({ myProperty: value });
	}
}

export { UmbMyEntityWorkspaceContext as api };
```

## 6. Element

Consumes context, observes data, renders UI, dispatches user actions back to context.

```typescript
import { UMB_MY_ENTITY_WORKSPACE_CONTEXT } from '../my-entity-workspace.context-token.js';
import type { UmbMyEntityDetailModel } from '../../types.js';
import { customElement, html, state, nothing } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';

@customElement('umb-my-entity-workspace-view')
export class UmbMyEntityWorkspaceViewElement extends UmbLitElement {
	@state()
	private _data?: UmbMyEntityDetailModel;

	#workspaceContext?: typeof UMB_MY_ENTITY_WORKSPACE_CONTEXT.TYPE;

	constructor() {
		super();

		this.consumeContext(UMB_MY_ENTITY_WORKSPACE_CONTEXT, (context) => {
			this.#workspaceContext = context;

			this.observe(context.data, (data) => {
				this._data = data;
			});
		});
	}

	#onChange(event: Event) {
		const value = (event.target as HTMLInputElement).value;
		this.#workspaceContext?.setMyProperty(value);
	}

	override render() {
		if (!this._data) return nothing;

		return html`
			<uui-box>
				<umb-property-layout label=${this.localize.term('myEntity_myProperty')}>
					<uui-input
						slot="editor"
						.value=${this._data.myProperty}
						@input=${this.#onChange}></uui-input>
				</umb-property-layout>
			</uui-box>
		`;
	}
}
```

## 7. Manifests

```typescript
export const manifests: Array<UmbExtensionManifest> = [
	{
		type: 'repository',
		alias: 'Umb.Repository.MyEntity.Detail',
		name: 'My Entity Detail Repository',
		api: () => import('./my-entity-detail.repository.js'),
	},
	{
		type: 'store',
		alias: 'Umb.Store.MyEntity.Detail',
		name: 'My Entity Detail Store',
		api: () => import('./my-entity-detail.store.js'),
	},
];
```

Manifests are lazy-loaded — the `api: () => import(...)` pattern ensures code is only loaded when needed.
