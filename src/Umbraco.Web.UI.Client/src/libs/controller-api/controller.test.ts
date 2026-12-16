import type { UmbControllerHostElement } from './controller-host-element.interface.js';
import { UmbControllerHostElementMixin } from './controller-host-element.mixin.js';
import { UmbControllerHostMixin } from './controller-host.mixin.js';
import type { UmbControllerAlias } from './controller-alias.type.js';
import type { UmbControllerHost } from './controller-host.interface.js';
import { expect } from '@open-wc/testing';
import { customElement } from '@umbraco-cms/backoffice/external/lit';

@customElement('test-my-controller-host')
class UmbTestControllerHostElement extends UmbControllerHostElementMixin(HTMLElement) {}

class UmbTestControllerImplementation extends UmbControllerHostMixin(class {}) {
	testIsConnected = false;
	testIsDestroyed = false;
	testHostDisconnectedCalls = 0;

	private _host: UmbControllerHost;
	readonly controllerAlias: UmbControllerAlias;

	constructor(host: UmbControllerHost, controllerAlias?: UmbControllerAlias) {
		super();
		this._host = host;
		this.controllerAlias = controllerAlias ?? Symbol(); // This will fallback to a Symbol, ensuring that this class is only appended to the controller host once.
		this._host.addUmbController(this);
	}

	getHostElement() {
		// Different from class.mixin implementation is that we here have a ? to make sure the bad test can run.
		return this._host?.getHostElement();
	}

	override hostConnected(): void {
		super.hostConnected();
		this.testIsConnected = true;
	}
	override hostDisconnected(): void {
		super.hostDisconnected();
		this.testIsConnected = false;
		this.testHostDisconnectedCalls++;
	}

	public override destroy(): void {
		if (this._host) {
			this._host.removeUmbController(this);
			this._host = undefined as any;
		}
		super.destroy();
		this.testIsDestroyed = true;
	}
}

describe('UmbController', () => {
	let hostElement: UmbControllerHostElement;

	beforeEach(() => {
		hostElement = new UmbTestControllerHostElement();
	});

	describe('Controller Host Public API', () => {
		describe('methods', () => {
			it('has an hasUmbController method', () => {
				expect(hostElement).to.have.property('hasUmbController').that.is.a('function');
			});
			it('has an getUmbControllers method', () => {
				expect(hostElement).to.have.property('getUmbControllers').that.is.a('function');
			});
			it('has an getUmbControllerByAlias method', () => {
				expect(hostElement).to.have.property('getUmbControllerByAlias').that.is.a('function');
			});
			it('has an addUmbController method', () => {
				expect(hostElement).to.have.property('addUmbController').that.is.a('function');
			});
			it('has an removeUmbControllerByAlias method', () => {
				expect(hostElement).to.have.property('removeUmbControllerByAlias').that.is.a('function');
			});
			it('has an removeUmbController method', () => {
				expect(hostElement).to.have.property('removeUmbController').that.is.a('function');
			});
			it('has an hostConnected method', () => {
				expect(hostElement).to.have.property('hostConnected').that.is.a('function');
			});
			it('has an hostDisconnected method', () => {
				expect(hostElement).to.have.property('hostDisconnected').that.is.a('function');
			});
			it('has an destroy method', () => {
				expect(hostElement).to.have.property('destroy').that.is.a('function');
			});
		});
	});

	describe('Controller Public API', () => {
		let controller: UmbTestControllerImplementation;
		beforeEach(() => {
			controller = new UmbTestControllerImplementation(hostElement, 'my-test-controller-alias');
		});

		describe('methods', () => {
			it('has an controllerAlias property', () => {
				expect(controller).to.have.property('controllerAlias').that.is.a('string');
				expect(controller.controllerAlias).to.be.equal('my-test-controller-alias');
			});
			it('has an hasUmbController method', () => {
				expect(controller).to.have.property('hasUmbController').that.is.a('function');
			});
			it('has an getUmbControllers method', () => {
				expect(controller).to.have.property('getUmbControllers').that.is.a('function');
			});
			it('has an getUmbControllerByAlias method', () => {
				expect(controller).to.have.property('getUmbControllerByAlias').that.is.a('function');
			});
			it('has an addUmbController method', () => {
				expect(controller).to.have.property('addUmbController').that.is.a('function');
			});
			it('has an removeUmbControllerByAlias method', () => {
				expect(controller).to.have.property('removeUmbControllerByAlias').that.is.a('function');
			});
			it('has an removeUmbController method', () => {
				expect(controller).to.have.property('removeUmbController').that.is.a('function');
			});
			it('has an hostConnected method', () => {
				expect(controller).to.have.property('hostConnected').that.is.a('function');
			});
			it('has an hostDisconnected method', () => {
				expect(controller).to.have.property('hostDisconnected').that.is.a('function');
			});
			it('has an destroy method', () => {
				expect(controller).to.have.property('destroy').that.is.a('function');
			});
		});
	});

	describe('Retrieving controllers', () => {
		it('getUmbControllerByAlias returns the controller with the given alias', () => {
			const first = new UmbTestControllerImplementation(hostElement, 'first-alias');
			const second = new UmbTestControllerImplementation(hostElement, 'second-alias');

			expect(hostElement.getUmbControllerByAlias('first-alias')).to.equal(first);
			expect(hostElement.getUmbControllerByAlias('second-alias')).to.equal(second);
		});

		it('getUmbControllerByAlias returns undefined when no controller has the given alias', () => {
			new UmbTestControllerImplementation(hostElement, 'first-alias');

			expect(hostElement.getUmbControllerByAlias('unknown-alias')).to.be.undefined;
			expect(hostElement.getUmbControllerByAlias(undefined)).to.be.undefined;
		});

		it('getUmbControllers returns a copy of the assigned controllers', () => {
			const first = new UmbTestControllerImplementation(hostElement);
			const second = new UmbTestControllerImplementation(hostElement);

			const controllers = hostElement.getUmbControllers();
			expect(controllers).to.deep.equal([first, second]);

			controllers.length = 0;
			expect(hostElement.getUmbControllers()).to.have.lengthOf(2);
		});

		describe('deprecated filterMethod argument', () => {
			const originalWarn = console.warn;
			let warnings: Array<string>;

			beforeEach(() => {
				warnings = [];
				console.warn = (message: string) => warnings.push(message);
			});

			afterEach(() => {
				console.warn = originalWarn;
			});

			it('still filters the controllers and logs a deprecation warning', () => {
				const first = new UmbTestControllerImplementation(hostElement, 'first-alias');
				new UmbTestControllerImplementation(hostElement, 'second-alias');

				const controllers = hostElement.getUmbControllers((ctrl) => ctrl.controllerAlias === 'first-alias');

				expect(controllers).to.deep.equal([first]);
				expect(warnings).to.have.lengthOf(1);
				expect(warnings[0]).to.contain('getUmbControllers()');
				expect(warnings[0]).to.contain('getUmbControllerByAlias()');
			});

			it('does not log a deprecation warning when called without an argument', () => {
				new UmbTestControllerImplementation(hostElement);

				hostElement.getUmbControllers();

				expect(warnings).to.have.lengthOf(0);
			});
		});
	});

	describe('Controllers lifecycle', () => {
		it('host-element relation is removed when destroyed', () => {
			const ctrl = new UmbTestControllerImplementation(hostElement);

			// The host does own a reference to its controller:
			expect(hostElement.hasUmbController(ctrl)).to.be.true;
			// The controller does own a reference to its host:
			expect(hostElement.getHostElement()).to.be.equal(hostElement);

			ctrl.destroy();

			// The relation is removed:
			expect(hostElement.hasUmbController(ctrl)).to.be.false;
			expect(ctrl.getHostElement()).to.be.undefined;
			expect(ctrl.testIsConnected).to.be.false;
			expect(ctrl.testIsDestroyed).to.be.true;
		});

		it('controller is removed from host when destroyed', () => {
			const ctrl = new UmbTestControllerImplementation(hostElement);
			const subCtrl = new UmbTestControllerImplementation(ctrl);

			expect(hostElement.hasUmbController(ctrl)).to.be.true;
			expect(ctrl.hasUmbController(subCtrl)).to.be.true;

			ctrl.destroy();

			expect(hostElement.hasUmbController(ctrl)).to.be.false;
			expect(ctrl.testIsConnected).to.be.false;
			expect(ctrl.testIsDestroyed).to.be.true;
			expect(ctrl.hasUmbController(subCtrl)).to.be.false;
			expect(subCtrl.testIsConnected).to.be.false;
			expect(subCtrl.testIsDestroyed).to.be.true;
		});

		it('controller is destroyed when removed from host', () => {
			const ctrl = new UmbTestControllerImplementation(hostElement);
			const subCtrl = new UmbTestControllerImplementation(ctrl);

			expect(ctrl.testIsDestroyed).to.be.false;
			expect(subCtrl.testIsDestroyed).to.be.false;
			expect(hostElement.hasUmbController(ctrl)).to.be.true;
			expect(ctrl.hasUmbController(subCtrl)).to.be.true;

			hostElement.removeUmbController(ctrl);

			expect(ctrl.testIsDestroyed).to.be.true;
			expect(hostElement.hasUmbController(ctrl)).to.be.false;
			expect(subCtrl.testIsDestroyed).to.be.true;
			expect(ctrl.hasUmbController(subCtrl)).to.be.false;
		});

		it('all controllers are destroyed when the hosting controller gets destroyed', () => {
			const ctrl = new UmbTestControllerImplementation(hostElement);
			const subCtrl = new UmbTestControllerImplementation(ctrl);
			const subCtrl2 = new UmbTestControllerImplementation(ctrl);
			const subSubCtrl1 = new UmbTestControllerImplementation(subCtrl);
			const subSubCtrl2 = new UmbTestControllerImplementation(subCtrl);

			expect(ctrl.testIsDestroyed).to.be.false;
			expect(hostElement.hasUmbController(ctrl)).to.be.true;
			// Subs:
			expect(subCtrl.testIsDestroyed).to.be.false;
			expect(subCtrl2.testIsDestroyed).to.be.false;
			expect(ctrl.hasUmbController(subCtrl)).to.be.true;
			expect(ctrl.hasUmbController(subCtrl2)).to.be.true;
			// Sub subs:
			expect(subSubCtrl1.testIsDestroyed).to.be.false;
			expect(subSubCtrl2.testIsDestroyed).to.be.false;
			expect(subCtrl.hasUmbController(subSubCtrl1)).to.be.true;
			expect(subCtrl.hasUmbController(subSubCtrl2)).to.be.true;

			ctrl.destroy();

			expect(ctrl.testIsDestroyed).to.be.true;
			expect(hostElement.hasUmbController(ctrl)).to.be.false;
			// Subs:
			expect(subCtrl.testIsDestroyed).to.be.true;
			expect(subCtrl2.testIsDestroyed).to.be.true;
			expect(ctrl.hasUmbController(subCtrl)).to.be.false;
			expect(ctrl.hasUmbController(subCtrl2)).to.be.false;
			// Sub subs:
			expect(subSubCtrl1.testIsDestroyed).to.be.true;
			expect(subSubCtrl2.testIsDestroyed).to.be.true;
			expect(subCtrl.hasUmbController(subSubCtrl1)).to.be.false;
			expect(subCtrl.hasUmbController(subSubCtrl2)).to.be.false;
		});

		it('hostConnected & hostDisconnected is triggered accordingly to the state of the controller host.', () => {
			const ctrl = new UmbTestControllerImplementation(hostElement);
			const subCtrl = new UmbTestControllerImplementation(ctrl);

			expect(hostElement.hasUmbController(ctrl)).to.be.true;
			expect(ctrl.hasUmbController(subCtrl)).to.be.true;
			expect(ctrl.testIsConnected).to.be.false;
			expect(subCtrl.testIsConnected).to.be.false;

			document.body.appendChild(hostElement);

			expect(ctrl.testIsConnected).to.be.true;
			expect(subCtrl.testIsConnected).to.be.true;

			document.body.removeChild(hostElement);

			expect(ctrl.testIsConnected).to.be.false;
			expect(subCtrl.testIsConnected).to.be.false;
		});

		it('hostConnected is triggered if controller host is already connected at time of adding controller.', async () => {
			document.body.appendChild(hostElement);

			const ctrl = new UmbTestControllerImplementation(hostElement);
			const subCtrl = new UmbTestControllerImplementation(ctrl);

			expect(hostElement.hasUmbController(ctrl)).to.be.true;
			expect(ctrl.hasUmbController(subCtrl)).to.be.true;
			expect(ctrl.testIsConnected).to.be.false;
			expect(subCtrl.testIsConnected).to.be.false;

			// Wait one JS cycle, to ensure that the hostConnected is triggered. (Currently its by design that we trigger the hostConnected with one cycle delay)
			await Promise.resolve();

			expect(ctrl.testIsConnected).to.be.true;
			expect(subCtrl.testIsConnected).to.be.true;

			document.body.removeChild(hostElement);

			expect(ctrl.testIsConnected).to.be.false;
			expect(subCtrl.testIsConnected).to.be.false;
		});

		it('hostDisconnected is triggered if controller host has been disconnected at time of adding controller.', async () => {
			document.body.appendChild(hostElement);
			document.body.removeChild(hostElement);

			const ctrl = new UmbTestControllerImplementation(hostElement);
			const subCtrl = new UmbTestControllerImplementation(ctrl);

			// Wait one JS cycle, to ensure that the hostDisconnected is triggered.
			await Promise.resolve();

			expect(ctrl.testHostDisconnectedCalls).to.equal(1);
			expect(subCtrl.testHostDisconnectedCalls).to.equal(1);

			document.body.appendChild(hostElement);

			expect(ctrl.testIsConnected).to.be.true;
			expect(subCtrl.testIsConnected).to.be.true;

			document.body.removeChild(hostElement);
		});

		it('hostDisconnected is not triggered if controller host has never been connected at time of adding controller.', async () => {
			const ctrl = new UmbTestControllerImplementation(hostElement);

			await Promise.resolve();

			expect(ctrl.testHostDisconnectedCalls).to.equal(0);
		});

		it('hostDisconnected is not triggered if controller host reconnects before the controller is notified.', async () => {
			document.body.appendChild(hostElement);
			document.body.removeChild(hostElement);

			const ctrl = new UmbTestControllerImplementation(hostElement);
			document.body.appendChild(hostElement);

			await Promise.resolve();

			expect(ctrl.testHostDisconnectedCalls).to.equal(0);
			expect(ctrl.testIsConnected).to.be.true;

			document.body.removeChild(hostElement);
		});

		it('controllers added in the same tick to a connected host are each notified once, in the order they were added.', async () => {
			document.body.appendChild(hostElement);

			const notified: Array<string> = [];
			const createCtrl = (name: string) => {
				const ctrl = {
					controllerAlias: Symbol(name),
					hostConnected: () => notified.push(name),
					hostDisconnected: () => {},
					destroy: () => hostElement.removeUmbController(ctrl),
				};
				return ctrl;
			};

			hostElement.addUmbController(createCtrl('a'));
			hostElement.addUmbController(createCtrl('b'));
			hostElement.addUmbController(createCtrl('c'));

			expect(notified).to.have.lengthOf(0);

			await Promise.resolve();

			expect(notified).to.deep.equal(['a', 'b', 'c']);

			document.body.removeChild(hostElement);
		});

		it('a controller added while other controllers are being notified is notified as well.', async () => {
			document.body.appendChild(hostElement);

			let lateCtrl: UmbTestControllerImplementation | undefined;
			const ctrl = {
				controllerAlias: Symbol(),
				hostConnected: () => {
					lateCtrl = new UmbTestControllerImplementation(hostElement);
				},
				hostDisconnected: () => {},
				destroy: () => hostElement.removeUmbController(ctrl),
			};
			hostElement.addUmbController(ctrl);

			await Promise.resolve();
			await Promise.resolve();

			expect(lateCtrl?.testIsConnected).to.be.true;

			document.body.removeChild(hostElement);
		});

		it('a controller added while other controllers are being notified is notified one microtask later.', async () => {
			document.body.appendChild(hostElement);

			let lateCtrl: UmbTestControllerImplementation | undefined;
			const ctrl = {
				controllerAlias: Symbol(),
				hostConnected: () => {
					lateCtrl = new UmbTestControllerImplementation(hostElement);
				},
				hostDisconnected: () => {},
				destroy: () => hostElement.removeUmbController(ctrl),
			};
			hostElement.addUmbController(ctrl);

			await Promise.resolve();

			expect(lateCtrl).to.not.be.undefined;
			expect(lateCtrl?.testIsConnected).to.be.false;

			await Promise.resolve();

			expect(lateCtrl?.testIsConnected).to.be.true;

			document.body.removeChild(hostElement);
		});

		it('hostConnected is triggered once if controller host disconnects and reconnects before the controller is notified.', async () => {
			document.body.appendChild(hostElement);

			let connectedCalls = 0;
			const ctrl = {
				controllerAlias: Symbol(),
				hostConnected: () => connectedCalls++,
				hostDisconnected: () => {},
				destroy: () => hostElement.removeUmbController(ctrl),
			};
			hostElement.addUmbController(ctrl);

			document.body.removeChild(hostElement);
			document.body.appendChild(hostElement);

			await Promise.resolve();

			expect(connectedCalls).to.equal(1);

			document.body.removeChild(hostElement);
		});

		it('hostConnected is triggered once for a pending controller if the host disconnects and reconnects while pending controllers are being notified.', async () => {
			document.body.appendChild(hostElement);

			let hasMovedHost = false;
			const movingCtrl = {
				controllerAlias: Symbol(),
				hostConnected: () => {
					if (hasMovedHost) return;
					hasMovedHost = true;
					document.body.removeChild(hostElement);
					document.body.appendChild(hostElement);
				},
				hostDisconnected: () => {},
				destroy: () => hostElement.removeUmbController(movingCtrl),
			};
			let connectedCalls = 0;
			const ctrl = {
				controllerAlias: Symbol(),
				hostConnected: () => connectedCalls++,
				hostDisconnected: () => {},
				destroy: () => hostElement.removeUmbController(ctrl),
			};
			hostElement.addUmbController(movingCtrl);
			hostElement.addUmbController(ctrl);

			await Promise.resolve();

			expect(hasMovedHost).to.be.true;
			expect(connectedCalls).to.equal(1);

			document.body.removeChild(hostElement);
		});
	});

	describe('Controllers changing the host while it notifies them', () => {
		const createCtrl = (onConnected?: () => void, onDisconnected?: () => void) => {
			const ctrl = {
				controllerAlias: Symbol(),
				connectedCalls: 0,
				disconnectedCalls: 0,
				hostConnected: () => {
					ctrl.connectedCalls++;
					onConnected?.();
				},
				hostDisconnected: () => {
					ctrl.disconnectedCalls++;
					onDisconnected?.();
				},
				destroy: () => hostElement.removeUmbController(ctrl),
			};
			return ctrl;
		};

		it('a controller removed during hostConnected does not make the host skip the next controller.', () => {
			const first = createCtrl();
			const removesItself = createCtrl(() => removesItself.destroy());
			const next = createCtrl();
			const last = createCtrl();
			hostElement.addUmbController(first);
			hostElement.addUmbController(removesItself);
			hostElement.addUmbController(next);
			hostElement.addUmbController(last);

			document.body.appendChild(hostElement);

			expect(first.connectedCalls).to.equal(1);
			expect(removesItself.connectedCalls).to.equal(1);
			expect(next.connectedCalls).to.equal(1);
			expect(last.connectedCalls).to.equal(1);

			document.body.removeChild(hostElement);
		});

		it('a controller removing an already notified controller during hostConnected does not make the host skip the next controller.', () => {
			const first = createCtrl();
			const removesFirst = createCtrl(() => first.destroy());
			const next = createCtrl();
			hostElement.addUmbController(first);
			hostElement.addUmbController(removesFirst);
			hostElement.addUmbController(next);

			document.body.appendChild(hostElement);

			expect(removesFirst.connectedCalls).to.equal(1);
			expect(next.connectedCalls).to.equal(1);

			document.body.removeChild(hostElement);
		});

		it('a controller removed during hostDisconnected does not make the host skip the next controller.', () => {
			const removesItself = createCtrl(undefined, () => removesItself.destroy());
			const next = createCtrl();
			hostElement.addUmbController(removesItself);
			hostElement.addUmbController(next);
			document.body.appendChild(hostElement);

			document.body.removeChild(hostElement);

			expect(next.disconnectedCalls).to.equal(1);
		});

		it('a controller disconnecting and reconnecting the host during hostConnected does not make the host notify the next controller twice.', () => {
			let hasMovedHost = false;
			const movesHost = createCtrl(() => {
				if (hasMovedHost) return;
				hasMovedHost = true;
				document.body.removeChild(hostElement);
				document.body.appendChild(hostElement);
			});
			const next = createCtrl();
			hostElement.addUmbController(movesHost);
			hostElement.addUmbController(next);

			document.body.appendChild(hostElement);

			expect(hasMovedHost).to.be.true;
			expect(next.disconnectedCalls).to.equal(1);
			expect(next.connectedCalls).to.equal(1);

			document.body.removeChild(hostElement);
		});
	});

	describe('Pre-initialization (addInitializer timing)', () => {
		it('allows addUmbController from a Lit addInitializer (before class fields initialize)', async () => {
			let hostConnectedFired = false;
			let initializerRan = false;

			const { UmbLitElement } = await import('@umbraco-cms/backoffice/lit-element');

			class EarlyAdderElement extends UmbLitElement {
				static {
					this.addInitializer((instance: any) => {
						initializerRan = true;
						const ctrl = {
							controllerAlias: Symbol('early'),
							hostConnected: () => {
								hostConnectedFired = true;
							},
							hostDisconnected: () => {},
							destroy: () => instance.removeUmbController(ctrl),
						};
						instance.addUmbController(ctrl);
					});
				}
			}
			customElements.define('test-early-adder-element', EarlyAdderElement);

			const el = new EarlyAdderElement();
			expect(initializerRan, 'addInitializer should have run during construction').to.be.true;

			document.body.appendChild(el);
			await Promise.resolve();

			expect(hostConnectedFired, 'hostConnected should fire after the host connects').to.be.true;

			document.body.removeChild(el);
		});
	});

	describe('Controllers against other Controllers', () => {
		it('controller is replaced by another controller using the same string as controller-alias', () => {
			const firstCtrl = new UmbTestControllerImplementation(hostElement, 'my-test-alias');
			const secondCtrl = new UmbTestControllerImplementation(hostElement, 'my-test-alias');

			expect(hostElement.hasUmbController(firstCtrl)).to.be.false;
			expect(hostElement.hasUmbController(secondCtrl)).to.be.true;
		});

		it('controller is replaced by another controller using the the same symbol as controller-alias', () => {
			const mySymbol = Symbol();
			const firstCtrl = new UmbTestControllerImplementation(hostElement, mySymbol);
			const secondCtrl = new UmbTestControllerImplementation(hostElement, mySymbol);

			expect(hostElement.hasUmbController(firstCtrl)).to.be.false;
			expect(hostElement.hasUmbController(secondCtrl)).to.be.true;
		});

		it('controller is not replacing another controller when using the undefined as controller-alias', () => {
			const firstCtrl = new UmbTestControllerImplementation(hostElement, undefined);
			const secondCtrl = new UmbTestControllerImplementation(hostElement, undefined);

			expect(hostElement.hasUmbController(firstCtrl)).to.be.true;
			expect(hostElement.hasUmbController(secondCtrl)).to.be.true;
		});

		it('sub controllers is not replacing sub controllers of another host when using the same controller-alias', () => {
			const mySymbol = Symbol();

			const firstCtrl = new UmbTestControllerImplementation(hostElement, undefined);
			const secondCtrl = new UmbTestControllerImplementation(hostElement, undefined);

			const firstSubCtrl = new UmbTestControllerImplementation(firstCtrl, mySymbol);
			const secondSubCtrl = new UmbTestControllerImplementation(secondCtrl, mySymbol);

			expect(firstCtrl.hasUmbController(firstSubCtrl)).to.be.true;
			expect(secondCtrl.hasUmbController(secondSubCtrl)).to.be.true;
		});
	});
});
