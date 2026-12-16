import type { UmbControllerHost } from './controller-host.interface.js';
import type { UmbController } from './controller.interface.js';
import type { ClassConstructor } from '@umbraco-cms/backoffice/extension-api';

export interface UmbControllerHostBaseDeclaration extends Omit<UmbControllerHost, 'getHostElement'> {
	hostConnected(): void;
	hostDisconnected(): void;
	destroy(): void;
}

/**
 * This mixin enables a class to host controllers.
 * This enables controllers to be added to the life cycle of this element.
 *
 * Internal storage uses TypeScript `private` + lazy `??=` initialization — the
 * same pattern Lit's ReactiveElement uses for its own ReactiveController list.
 * This allows `addUmbController` to be called during `addInitializer`
 * callbacks (which run before subclass class-field initializers), mirroring
 * Lit's behavior.
 * @param {object} superClass - superclass to be extended.
 * @mixin
 * @returns {UmbControllerHost} - A class which extends the given superclass.
 */
export const UmbControllerHostMixin = <T extends ClassConstructor>(superClass: T) => {
	class UmbControllerHostBaseClass extends superClass implements UmbControllerHostBaseDeclaration {
		// Declared as TS `private` without an initializer so access is safe
		// before the class's class-field initializers run (i.e. during Lit's
		// `addInitializer` callbacks which fire inside `super()`).
		private _controllers?: UmbController[];
		private _attached?: boolean;
		// Pending controllers are those added during the current microtask but not yet notified of the host's state.
		// When undefined no microtask is scheduled, so notice the state of being defined is used to determine if a microtask is pending.
		private _pendingControllers?: UmbController[];

		getHostElement() {
			return undefined as any;
		}

		/**
		 * Tests if a controller is assigned to this element.
		 * @param {UmbController} ctrl - The controller to check for.
		 * @returns {boolean} - true if the controller is assigned
		 */
		hasUmbController(ctrl: UmbController): boolean {
			return (this._controllers?.indexOf(ctrl) ?? -1) !== -1;
		}

		/**
		 * Retrieve the controller of this element with the given alias.
		 * @param {string | symbol} controllerAlias - The alias of the controller to retrieve.
		 * @returns {UmbController | undefined} - the controller assigned with the given alias, or undefined if there is none.
		 */
		getUmbControllerByAlias(controllerAlias: UmbController['controllerAlias']): UmbController | undefined {
			if (controllerAlias === undefined) return undefined;
			return this._controllers?.find((x) => x.controllerAlias === controllerAlias);
		}

		/**
		 * Retrieve the controllers of this element.
		 * @returns {Array<UmbController>} - a copy of the currently assigned controllers.
		 */
		getUmbControllers(): Array<UmbController>;
		// TODO: Remove filterMethod argument in v22
		/**
		 * @deprecated Deprecated since v20. Use `getUmbControllerByAlias()` to look up a controller by its alias, or filter the result of `getUmbControllers()`. The `filterMethod` argument will be removed in v22.
		 * @param {(ctrl: UmbController) => boolean} filterMethod - filter method
		 * @returns {Array<UmbController>} - currently assigned controllers passing the filter method.
		 */
		getUmbControllers(filterMethod: (ctrl: UmbController) => boolean): Array<UmbController>;
		getUmbControllers(filterMethod?: (ctrl: UmbController) => boolean): Array<UmbController> {
			if (filterMethod) {
				// Libs cannot import UmbDeprecation, so this replicates the message format of its warning.
				console.warn(
					'Umbraco Backoffice: The `filterMethod` argument of `getUmbControllers()` is deprecated. The feature will be removed in version 22.0.0. Use `getUmbControllerByAlias()` to look up a controller by its alias, or filter the returned array: `getUmbControllers().filter(...)`.',
				);
				return this._controllers?.filter(filterMethod) ?? [];
			}
			return this._controllers ? [...this._controllers] : [];
		}

		/**
		 * Append a controller to this element.
		 * @param {UmbController} ctrl - the controller to append to this host.
		 */
		addUmbController(ctrl: UmbController): void {
			const controllers = (this._controllers ??= []);

			// If this specific class is already added, then skip out.
			if (controllers.includes(ctrl)) {
				return;
			}

			// Check if there is one already with same unique
			this.removeUmbControllerByAlias(ctrl.controllerAlias);

			controllers.push(ctrl);
			if (this._attached !== undefined) {
				// The controller has not finished its constructor at this point, so it is brought in line with the host's state in a microtask. One microtask serves all controllers added in the same tick. [NL]
				if (this._pendingControllers) {
					this._pendingControllers.push(ctrl);
				} else {
					this._pendingControllers = [ctrl];
					queueMicrotask(() => this.#notifyPendingControllers());
				}
			}
		}

		// Position and end of the loop notifying the controllers of a host state change. Defined only while that loop runs.
		private _notifyIndex?: number;
		private _notifyEnd?: number;
		// The list of controllers currently being notified.
		#notifyingControllers?: UmbController[];
		#notifyPendingControllers(): void {
			const pending = this._pendingControllers;
			if (!pending) return;
			// From here on, added controllers start a new list with a microtask of their own.
			this._pendingControllers = undefined;
			this.#notifyingControllers = pending;
			for (const ctrl of pending) {
				if (this.#notifyingControllers !== pending) return;
				if (this._controllers?.includes(ctrl)) {
					if (this._attached) {
						ctrl.hostConnected();
					} else {
						ctrl.hostDisconnected();
					}
				}
			}
			this.#notifyingControllers = undefined;
		}

		/**
		 * Remove a controller from this element.
		 * Notice this will also destroy the controller.
		 * @param {UmbController} ctrl - The controller to remove and destroy from this host.
		 */
		removeUmbController(ctrl: UmbController): void {
			if (!this._controllers) return;
			const index = this._controllers.indexOf(ctrl);
			if (index !== -1) {
				this._controllers.splice(index, 1);
				// Keep the notification loop in step with the shifted list, so no controller is skipped or notified twice.
				if (this._notifyIndex !== undefined && this._notifyEnd !== undefined && index < this._notifyEnd) {
					this._notifyEnd--;
					if (index < this._notifyIndex) {
						this._notifyIndex--;
					}
				}
				if (this._attached) {
					ctrl.hostDisconnected();
				}
				ctrl.destroy();
			}
		}

		/**
		 * Remove a controller from this element by its alias.
		 * Notice this will also destroy the controller.
		 * @param {string | symbol} controllerAlias The alias of the controller(s) to remove.
		 */
		removeUmbControllerByAlias(controllerAlias: UmbController['controllerAlias']): void {
			if (!controllerAlias) return;
			// An alias is unique within a host, so there is at most one match.
			const ctrl = this.getUmbControllerByAlias(controllerAlias);
			if (ctrl) {
				this.removeUmbController(ctrl);
			}
		}

		hostConnected(): void {
			this._attached = true;
			this._pendingControllers = this.#notifyingControllers = undefined;
			this.#notifyControllers(true);
		}

		hostDisconnected(): void {
			this._attached = false;
			this._pendingControllers = this.#notifyingControllers = undefined;
			this.#notifyControllers(false);
		}

		#notifyControllers(connected: boolean): void {
			const controllers = this._controllers;
			if (!controllers) return;
			// Controllers added while notifying are beyond the end, and left to the pending notification.
			this._notifyIndex = 0;
			this._notifyEnd = controllers.length;
			// A host state change from within the loop runs a loop of its own, which notifies every controller and clears the fields, ending this one.
			while (this._notifyIndex !== undefined && this._notifyEnd !== undefined && this._notifyIndex < this._notifyEnd) {
				const ctrl = controllers[this._notifyIndex++];
				if (connected) {
					ctrl.hostConnected();
				} else {
					ctrl.hostDisconnected();
				}
			}
			this._notifyIndex = this._notifyEnd = undefined;
		}

		destroy(): void {
			if (!this._controllers) return;
			let ctrl: UmbController | undefined;
			let prev = null;
			// Note: A very important way of doing this loop, as foreach will skip over the next item if the current item is removed.
			while ((ctrl = this._controllers[0])) {
				ctrl.destroy();

				// Help developer realize that they made a mistake in code:
				if (ctrl === prev) {
					throw new Error(
						`Controller with controller alias: '${ctrl.controllerAlias?.toString()}' and class name: '${
							(ctrl as any).constructor.name
						}', does not remove it self when destroyed. This can cause memory leaks. Please fix this issue.\r\nThis usually occurs when you have a destroy() method that doesn't call super.destroy().`,
					);
				}
				prev = ctrl;
			}
			this._controllers.length = 0;
			this._pendingControllers = this.#notifyingControllers = undefined;
			this._notifyIndex = this._notifyEnd = undefined;
			this._attached = false;
		}
	}

	return UmbControllerHostBaseClass as unknown as ClassConstructor<UmbControllerHostBaseDeclaration> & T;
};
