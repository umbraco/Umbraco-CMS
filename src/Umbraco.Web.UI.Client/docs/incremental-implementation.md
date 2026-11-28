# Incremental Implementation
[← Umbraco Backoffice](../CLAUDE.md) | [← Monorepo Root](../../../CLAUDE.md)

Phase 2 of the [Agentic Workflow](./agentic-workflow.md): build a new feature step by step, verifying after each step.

---

**For New Feature (Component/Package)**:

**Step 1: Define Types**
```typescript
// 1. Create model interface
export interface UmbMyModel {
	id: string;
	name: string;
	description?: string;
}

// 2. Create manifest type
export interface UmbMyManifest extends UmbManifestBase {
	type: 'myType';
	// ... specific properties
}
```

**Verify**: TypeScript compiles, no errors

**Step 2: Create Repository**
```typescript
// 3. Data access layer
export class UmbMyRepository {
	async requestById(id: string) {
		// Fetch from API
		// Return { data } or { error }
	}
}
```

**Verify**: Repository compiles, basic structure correct

**Step 3: Create Store/Context**
```typescript
// 4. State management
export class UmbMyStore extends UmbStoreBase {
	// Observable state
}

export const UMB_MY_CONTEXT = new UmbContextToken<UmbMyContext>('UmbMyContext');

export class UmbMyContext extends UmbControllerBase {
	#repository = new UmbMyRepository();
	#store = new UmbMyStore(this);

	// Public API
}
```

**Verify**: Context compiles, can be consumed

**Step 4: Create Element**
```typescript
// 5. UI component
@customElement('umb-my-element')
export class UmbMyElement extends UmbLitElement {
	#context?: typeof UMB_MY_CONTEXT.TYPE;

	constructor() {
		super();
		this.consumeContext(UMB_MY_CONTEXT, (context) => {
			this.#context = context;
		});
	}

	render() {
		return html`<div>My Element</div>`;
	}
}
```

**Verify**: Element renders in browser, no console errors

**Step 5: Wire Up Interactions**
```typescript
// 6. Connect user interactions to logic
@customElement('umb-my-element')
export class UmbMyElement extends UmbLitElement {
    @state()
    private _data?: UmbMyModel;

	async #handleClick() {
		const { data, error } = await this.#context?.load();
		if (error) {
			this._error = error;
			return;
		}
		this._data = data;
	}

	render() {
		return html`
			<uui-button @click=${this.#handleClick} label="Load"></uui-button>
			${this._data ? html`<p>${this._data.name}</p>` : nothing}
		`;
	}
}
```

**Verify**: Interactions work, data flows correctly

**Step 6: Add Extension Manifest**
```typescript
// 7. Register extension
export const manifest: UmbManifestMyType = {
	type: 'myType',
	alias: 'My.Extension',
	name: 'My Extension',
	element: () => import('./my-element.element.js'),
};
```

**Verify**: Extension loads, manifest is valid

**Step 7: Write Tests**
```typescript
// 8. Unit tests
describe('UmbMyElement', () => {
	it('should render', async () => {
		const element = await fixture(html`<umb-my-element></umb-my-element>`);
		expect(element).to.exist;
	});

	it('should load data', async () => {
		// Test data loading
	});
});
```

**Verify**: Tests pass

**Step 8: Add Error Handling**
```typescript
// 9. Handle errors gracefully
async #handleClick() {
	try {
		this._loading = true;
		const { data, error } = await this.#context?.load();
		if (error) {
			this._error = 'Failed to load data';
			return;
		}
		this._data = data;
	} catch (error) {
		this._error = 'Unexpected error occurred';
		console.error('Load failed:', error);
	} finally {
		this._loading = false;
	}
}
```

**Step 9: Add localization**
```typescript
// 10. Add to src/Umbraco.Web.UI.Client/src/assets/lang/en.ts and other appropriate files
{
  actions: {
    load: 'Load'
  }
}

// 11. Use the localize helper (`this.localize.term()`) in the element
render() {
  return html`
	<uui-button @click=${this.#handleClick} label=${this.localize.term('actions_load')></uui-button>
		${this._data ? html`<p>${this._data.name}</p>` : ''}
	`;
}

async #handleClick() {
	try {
		this._loading = true;
		const { data, error } = await this.#context?.load();
		if (error) {
			this._error = this.localize.term('errors_receivedErrorFromServer');
			return;
		}
		this._data = data;
	} catch (error) {
		this._error = this.localize.term('errors_defaultError');
		console.error('Load failed:', error);
	} finally {
		this._loading = false;
	}
}

// 12. Outside elements (such as controllers), use the Localization Controller
export class UmbMyController extends UmbControllerBase {
  #localize = new UmbLocalizationController(this);
  #notificationContext?: typeof UMB_NOTIFICATION_CONTEXT.TYPE;

  constructor(host: UmbControllerHost) {
    super(host);

    this.consumeContext(UMB_NOTIFICATION_CONTEXT, (notificationContext) => {
      this.#notificationContext = notificationContext;
    });
  }

  fetchData() {
    // Show error
    this.#notificationContext?.peek('positive', {
      data: {
        headline: this.#localize.term('speechBubbles_onlineHeadline'),
        message: this.#localize.term('speechBubbles_onlineMessage'),
      },
    });
  }
}
```

**Verify**: Errors are handled, UI shows error state

**After Each Step**:
- ✅ Code compiles (no TypeScript errors)
- ✅ Tests pass (existing and new)
- ✅ Follows patterns (consistent with codebase)
- ✅ No breaking changes (or documented)
- ✅ ESLint passes
- ✅ Commit working code
