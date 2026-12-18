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
		private _umbControllers?: UmbController[];
		private _umbAttached?: boolean;
		// Pending controllers are those added during the current microtask but not yet notified of the host's state.
		// When undefined no microtask is scheduled, so notice the state of being defined is used to determine if a microtask is pending.
		private _umbPendingControllers?: UmbController[];

		getHostElement() {
			return undefined as any;
		}

		/**
		 * Tests if a controller is assigned to this element.
		 * @param {UmbController} ctrl - The controller to check for.
		 * @returns {boolean} - true if the controller is assigned
		 */
		hasUmbController(ctrl: UmbController): boolean {
			return (this._umbControllers?.indexOf(ctrl) ?? -1) !== -1;
		}

		/**
		 * Retrieve the controller of this element with the given alias.
		 * @param {string | symbol} controllerAlias - The alias of the controller to retrieve.
		 * @returns {UmbController | undefined} - the controller assigned with the given alias, or undefined if there is none.
		 */
		getUmbControllerByAlias(controllerAlias: UmbController['controllerAlias']): UmbController | undefined {
			if (controllerAlias === undefined) return undefined;
			return this._umbControllers?.find((x) => x.controllerAlias === controllerAlias);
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
				return this._umbControllers?.filter(filterMethod) ?? [];
			}
			return this._umbControllers ? [...this._umbControllers] : [];
		}

		/**
		 * Append a controller to this element.
		 * @param {UmbController} ctrl - the controller to append to this host.
		 */
		addUmbController(ctrl: UmbController): void {
			const controllers = (this._umbControllers ??= []);

			// If this specific class is already added, then skip out.
			if (controllers.includes(ctrl)) {
				return;
			}

			// Check if there is one already with same unique
			this.removeUmbControllerByAlias(ctrl.controllerAlias);

			controllers.push(ctrl);
			if (this._umbAttached !== undefined) {
				// The controller has not finished its constructor at this point, so it is brought in line with the host's state in a microtask. One microtask serves all controllers added in the same tick. [NL]
				if (this._umbPendingControllers) {
					this._umbPendingControllers.push(ctrl);
				} else {
					this._umbPendingControllers = [ctrl];
					queueMicrotask(() => this.#notifyPendingControllers());
				}
			}
		}

		// Position and end of the loop notifying the controllers of a host state change. Defined only while that loop runs.
		private _umbNotifyIndex?: number;
		private _umbNotifyEnd?: number;
		// The list of controllers currently being notified.
		#notifyingControllers?: UmbController[];
		#notifyPendingControllers(): void {
			const pending = this._umbPendingControllers;
			if (!pending) return;
			// From here on, added controllers start a new list with a microtask of their own.
			this._umbPendingControllers = undefined;
			this.#notifyingControllers = pending;
			for (const ctrl of pending) {
				if (this.#notifyingControllers !== pending) return;
				if (this._umbControllers?.includes(ctrl)) {
					if (this._umbAttached) {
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
			if (!this._umbControllers) return;
			const index = this._umbControllers.indexOf(ctrl);
			if (index !== -1) {
				this._umbControllers.splice(index, 1);
				// Keep the notification loop in step with the shifted list, so no controller is skipped or notified twice.
				if (this._umbNotifyIndex !== undefined && this._umbNotifyEnd !== undefined && index < this._umbNotifyEnd) {
					this._umbNotifyEnd--;
					if (index < this._umbNotifyIndex) {
						this._umbNotifyIndex--;
					}
				}
				if (this._umbAttached) {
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
			this._umbAttached = true;
			this._umbPendingControllers = this.#notifyingControllers = undefined;
			this.#notifyControllers(true);
		}

		hostDisconnected(): void {
			this._umbAttached = false;
			this._umbPendingControllers = this.#notifyingControllers = undefined;
			this.#notifyControllers(false);
		}

		#notifyControllers(connected: boolean): void {
			const controllers = this._umbControllers;
			if (!controllers) return;
			// Controllers added while notifying are beyond the end, and left to the pending notification.
			this._umbNotifyIndex = 0;
			this._umbNotifyEnd = controllers.length;
			// A host state change from within the loop runs a loop of its own, which notifies every controller and clears the fields, ending this one.
			while (
				this._umbNotifyIndex !== undefined &&
				this._umbNotifyEnd !== undefined &&
				this._umbNotifyIndex < this._umbNotifyEnd
			) {
				const ctrl = controllers[this._umbNotifyIndex++];
				if (connected) {
					ctrl.hostConnected();
				} else {
					ctrl.hostDisconnected();
				}
			}
			this._umbNotifyIndex = this._umbNotifyEnd = undefined;
		}

		destroy(): void {
			if (!this._umbControllers) return;
			let ctrl: UmbController | undefined;
			let prev = null;
			// Note: A very important way of doing this loop, as foreach will skip over the next item if the current item is removed.
			while ((ctrl = this._umbControllers[0])) {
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
			this._umbControllers.length = 0;
			this._umbPendingControllers = this.#notifyingControllers = undefined;
			this._umbNotifyIndex = this._umbNotifyEnd = undefined;
			this._umbAttached = false;
		}
	}

	return UmbControllerHostBaseClass as unknown as ClassConstructor<UmbControllerHostBaseDeclaration> & T;
};
