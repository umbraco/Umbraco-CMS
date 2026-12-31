import { UmbUfmRenderContext } from './ufm-render/ufm-render.context.js';
import { UmbUfmJsExpressionElement } from './ufm-js-expression.element.js';
import { expect, vi } from 'vitest';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';

@customElement('umb-test-ufm-js-expression-host')
class UmbTestUfmJsExpressionHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	renderContext = new UmbUfmRenderContext(this);
}

describe('UmbUfmJsExpressionElement', () => {
	const renderExpression = async (expression: string) => {
		const host = new UmbTestUfmJsExpressionHostElement();
		host.renderContext.setValue({ a: 1, b: 2, c: 3, caption: 'Hello', nested: { value: 4 }, list: [5, 6] });
		const element = new UmbUfmJsExpressionElement();
		element.textContent = expression;
		host.appendChild(element);
		document.body.appendChild(host);
		await element.updateComplete;
		return element.shadowRoot?.textContent?.trim();
	};

	afterEach(() => {
		document.body.innerHTML = '';
		vi.restoreAllMocks();
	});

	describe('valid expressions', () => {
		const deeplyNested = `${'('.repeat(200)}a + b${')'.repeat(200)}`;

		it.each([
			['caption', 'Hello'],
			['a + b * c', '7'],
			['a + nested.value', '5'],
			['a + list[1]', '7'],
			['missing || caption', 'Hello'],
			['a > b ? "yes" : "no"', 'no'],
			['(missing || { value: caption }).value', 'Hello'],
			['list.map((x) => x + a)', '6, 7'],
			[deeplyNested, '3'],
		])('renders the result of `%s`', async (expression, expected) => {
			expect(await renderExpression(expression)).to.equal(expected);
		});
	});

	// These made the parser loop forever, which froze the browser tab.
	describe('malformed expressions', () => {
		it.each([
			'caption || ${ umbContentName: image}',
			'a || b { }',
			'a + b {',
			'a + b * c {',
			'a + nested.value {',
			'a + list[0] {',
			'[a || b {]',
			'(x) => x + a {',
		])('reports `%s` and renders nothing', async (expression) => {
			const consoleError = vi.spyOn(console, 'error').mockImplementation(() => {});

			expect(await renderExpression(expression)).to.equal('');
			expect(consoleError).toHaveBeenCalledWith(`Error parsing expression: \`${expression}\``);
		});
	});
});
