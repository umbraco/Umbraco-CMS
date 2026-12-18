import { UmbViewController } from './view.controller.js';
import { expect } from 'vitest';
import { nextFrame } from '@open-wc/testing-helpers';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { umbLocalizationManager } from '@umbraco-cms/backoffice/localization-api';
import type { UmbLocalizationSet } from '@umbraco-cms/backoffice/localization-api';

@customElement('umb-test-view-controller-host')
class UmbTestViewControllerHostElement extends UmbLitElement {}

describe('UmbViewController', () => {
	let initialTitle: string;
	let hosts: Array<UmbTestViewControllerHostElement>;

	// Creates a view that is provided at its own host element, which makes it the active view once the host is connected.
	function createView(alias: string, parent: Element = document.body, inherit = false) {
		const host = new UmbTestViewControllerHostElement();
		const view = new UmbViewController(host, alias);
		if (inherit) {
			view.inherit();
		}
		view.provideAt(host);
		parent.appendChild(host);
		hosts.push(host);
		return { host, view };
	}

	function registerLocalization(localization: Record<string, string>) {
		umbLocalizationManager.registerLocalization({ $code: 'en', $dir: 'ltr', ...localization } as UmbLocalizationSet);
	}

	beforeEach(() => {
		initialTitle = document.title;
		hosts = [];
	});

	afterEach(() => {
		hosts.reverse().forEach((host) => host.remove());
		document.title = initialTitle;
	});

	describe('browser title', () => {
		it('sets the title of the active view', () => {
			const { view } = createView('plain');

			view.setTitle('My view');

			expect(document.title).to.equal('My view | Umbraco');
		});

		it('localizes a title that is a localization key', () => {
			registerLocalization({ viewControllerTest_known: 'Known title' });
			const { view } = createView('known');

			view.setTitle('#viewControllerTest_known');

			expect(document.title).to.equal('Known title | Umbraco');
		});

		it('localizes the title when its localization is registered after the title is set', async () => {
			const { view } = createView('late');
			view.setTitle('#viewControllerTest_late');
			expect(document.title).to.equal('#viewControllerTest_late | Umbraco');

			registerLocalization({ viewControllerTest_late: 'Late title' });
			await nextFrame();

			expect(view.getComputedTitle()).to.equal('Late title');
			expect(document.title).to.equal('Late title | Umbraco');
		});

		it('localizes the title of an inheriting view when the localization of its parent is registered later', async () => {
			const { host, view: parentView } = createView('parent');
			parentView.setTitle('#viewControllerTest_lateParent');
			const { view: childView } = createView('child', host, true);
			childView.setTitle('Child');
			await nextFrame();
			expect(document.title).to.equal('#viewControllerTest_lateParent | Child | Umbraco');

			registerLocalization({ viewControllerTest_lateParent: 'Late parent' });
			await nextFrame();

			expect(document.title).to.equal('Late parent | Child | Umbraco');
		});

		it('does not set the browser title when the localization of a view that is not active is registered', async () => {
			const { view: inactiveView } = createView('inactive');
			inactiveView.setTitle('#viewControllerTest_lateInactive');
			const { view: activeView } = createView('active');
			activeView.setTitle('Active view');
			expect(document.title).to.equal('Active view | Umbraco');

			registerLocalization({ viewControllerTest_lateInactive: 'Late inactive' });
			await nextFrame();

			expect(inactiveView.getComputedTitle()).to.equal('Late inactive');
			expect(document.title).to.equal('Active view | Umbraco');
		});

		it('does not set the browser title when the localization of a view that is not provided is registered', async () => {
			const { host: parentHost, view: parentView } = createView('parent');
			parentView.setTitle('Parent');
			// One element hosts a view for each of its routes and provides the one that is shown, like a section does for its dashboards.
			const routesHost = new UmbTestViewControllerHostElement();
			parentHost.appendChild(routesHost);
			const shownView = new UmbViewController(routesHost, 'shown');
			shownView.inherit();
			shownView.setTitle('Shown');
			const notShownView = new UmbViewController(routesHost, 'notShown');
			notShownView.inherit();
			notShownView.setTitle('#viewControllerTest_lateNotProvided');
			await nextFrame();
			const shownHost = new UmbTestViewControllerHostElement();
			routesHost.appendChild(shownHost);
			shownView.provideAt(shownHost);
			expect(document.title).to.equal('Parent | Shown | Umbraco');

			registerLocalization({ viewControllerTest_lateNotProvided: 'Late not provided' });
			await nextFrame();

			expect(notShownView.getComputedTitle()).to.equal('Parent | Late not provided');
			expect(document.title).to.equal('Parent | Shown | Umbraco');
		});

		it('restores the title of the active inheriting view when a view that took over is removed', async () => {
			const { host: parentHost, view: parentView } = createView('parent');
			parentView.setTitle('Parent');
			const { view: childView } = createView('child', parentHost, true);
			childView.setTitle('Child');
			await nextFrame();
			expect(document.title).to.equal('Parent | Child | Umbraco');

			const { host: overlayHost, view: overlayView } = createView('overlay', parentHost);
			overlayView.setTitle('Overlay');
			await nextFrame();
			expect(document.title).to.equal('Overlay | Umbraco');

			overlayHost.remove();
			await nextFrame();

			expect(childView.isActive).to.be.true;
			expect(document.title).to.equal('Parent | Child | Umbraco');
		});

		it('does not restore the title of a view that is no longer shown when a view that took over is removed', async () => {
			const { host: parentHost, view: parentView } = createView('parent');
			parentView.setTitle('Parent');
			// One element hosts a view for each of its routes and provides the one that is shown, like a workspace does for its tabs.
			const routesHost = new UmbTestViewControllerHostElement();
			parentHost.appendChild(routesHost);
			const shownView = new UmbViewController(routesHost, 'shown');
			shownView.inherit();
			shownView.setTitle('Shown');
			const previouslyShownView = new UmbViewController(routesHost, 'previouslyShown');
			previouslyShownView.inherit();
			previouslyShownView.setTitle('Previously shown');
			await nextFrame();
			const previouslyShownHost = new UmbTestViewControllerHostElement();
			routesHost.appendChild(previouslyShownHost);
			previouslyShownView.provideAt(previouslyShownHost);
			previouslyShownView.unprovide();
			previouslyShownHost.remove();
			const shownHost = new UmbTestViewControllerHostElement();
			routesHost.appendChild(shownHost);
			shownView.provideAt(shownHost);
			expect(document.title).to.equal('Parent | Shown | Umbraco');

			const { host: overlayHost, view: overlayView } = createView('overlay', parentHost);
			overlayView.setTitle('Overlay');
			await nextFrame();
			expect(document.title).to.equal('Overlay | Umbraco');

			overlayHost.remove();
			await nextFrame();

			expect(previouslyShownView.isActive).to.be.false;
			expect(document.title).to.equal('Parent | Shown | Umbraco');
		});

		it('restores the title of the active descendant views when a view that took over is removed from an ancestor', async () => {
			const { host: ancestorHost, view: ancestorView } = createView('ancestor');
			ancestorView.setTitle('Ancestor');
			const { host: parentHost, view: parentView } = createView('parent', ancestorHost);
			parentView.setTitle('Parent');
			const { view: childView } = createView('child', parentHost, true);
			childView.setTitle('Child');
			await nextFrame();
			expect(document.title).to.equal('Parent | Child | Umbraco');

			const { host: overlayHost, view: overlayView } = createView('overlay', ancestorHost);
			overlayView.setTitle('Overlay');
			await nextFrame();
			expect(document.title).to.equal('Overlay | Umbraco');

			overlayHost.remove();
			await nextFrame();

			expect(ancestorView.isActive).to.be.false;
			expect(document.title).to.equal('Parent | Child | Umbraco');
		});

		it('restores the title of the view that took over first when a view that took over from it is removed', async () => {
			const { host: parentHost, view: parentView } = createView('parent');
			parentView.setTitle('Parent');
			const { view: childView } = createView('child', parentHost, true);
			childView.setTitle('Child');
			const { host: firstOverlayHost, view: firstOverlayView } = createView('firstOverlay', parentHost);
			firstOverlayView.setTitle('First overlay');
			const { host: secondOverlayHost, view: secondOverlayView } = createView('secondOverlay', firstOverlayHost);
			secondOverlayView.setTitle('Second overlay');
			await nextFrame();
			expect(document.title).to.equal('Second overlay | Umbraco');

			secondOverlayHost.remove();
			await nextFrame();
			expect(document.title).to.equal('First overlay | Umbraco');

			firstOverlayHost.remove();
			await nextFrame();
			expect(document.title).to.equal('Parent | Child | Umbraco');
		});

		it('localizes the title when its localization is registered while the view is not connected', async () => {
			const { host, view } = createView('reconnected');
			view.setTitle('#viewControllerTest_lateDisconnected');
			host.remove();

			registerLocalization({ viewControllerTest_lateDisconnected: 'Late disconnected' });
			await nextFrame();
			document.body.appendChild(host);

			expect(document.title).to.equal('Late disconnected | Umbraco');
		});

		it('localizes the title again when the language changes to one that is already registered', async () => {
			const initialLanguage = umbLocalizationManager.documentLanguage;
			registerLocalization({ viewControllerTest_language: 'English' });
			umbLocalizationManager.registerLocalization({
				$code: 'da',
				$dir: 'ltr',
				viewControllerTest_language: 'Dansk',
			} as UmbLocalizationSet);
			await nextFrame();
			const { view } = createView('language');
			view.setTitle('#viewControllerTest_language');
			expect(document.title).to.equal('English | Umbraco');

			try {
				// Mirrors what the localization registry does when the backoffice language is switched.
				umbLocalizationManager.documentLanguage = 'da';
				umbLocalizationManager.connectedControllers.forEach((ctrl) => ctrl.documentUpdate());

				expect(document.title).to.equal('Dansk | Umbraco');
			} finally {
				umbLocalizationManager.documentLanguage = initialLanguage;
			}
		});
	});

	describe('provideAt', () => {
		it('is ignored once the view has been destroyed', () => {
			const host = new UmbTestViewControllerHostElement();
			document.body.appendChild(host);
			hosts.push(host);
			const view = new UmbViewController(host, 'destroyed');
			view.destroy();

			expect(() => view.provideAt(host)).not.to.throw();
			expect(() => view.unprovide()).not.to.throw();
		});
	});
});
