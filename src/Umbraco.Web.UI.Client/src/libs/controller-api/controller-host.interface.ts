import type { UmbController } from './controller.interface.js';

export interface UmbControllerHost {
	hasUmbController(controller: UmbController): boolean;
	getUmbControllerByAlias(alias: UmbController['controllerAlias']): UmbController | undefined;
	getUmbControllers(): UmbController[];
	/**
	 * @deprecated Deprecated since v20. Use `getUmbControllerByAlias()` to look up a controller by its alias, or filter the result of `getUmbControllers()`. The `filterMethod` argument will be removed in v22.
	 */
	getUmbControllers(filterMethod: (ctrl: UmbController) => boolean): UmbController[];
	addUmbController(controller: UmbController): void;
	removeUmbControllerByAlias(unique: UmbController['controllerAlias']): void;
	removeUmbController(controller: UmbController): void;
	getHostElement(): Element;
}
