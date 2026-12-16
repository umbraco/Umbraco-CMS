import type { UmbControllerAlias } from './controller-alias.type.js';
import type { UmbControllerHost } from './controller-host.interface.js';
import type { UmbController } from './controller.interface.js';

export interface UmbControllerHostElement extends HTMLElement, UmbControllerHost {
	hasUmbController(controller: UmbController): boolean;
	getUmbControllerByAlias(alias: UmbControllerAlias): UmbController | undefined;
	getUmbControllers(): UmbController[];
	/**
	 * @deprecated Deprecated since v20. Use `getUmbControllerByAlias()` to look up a controller by its alias, or filter the result of `getUmbControllers()`. The `filterMethod` argument will be removed in v22.
	 */
	getUmbControllers(filterMethod: (ctrl: UmbController) => boolean): UmbController[];
	addUmbController(controller: UmbController): void;
	removeUmbControllerByAlias(alias: UmbControllerAlias): void;
	removeUmbController(controller: UmbController): void;
	getHostElement(): Element;

	destroy(): void;
}
