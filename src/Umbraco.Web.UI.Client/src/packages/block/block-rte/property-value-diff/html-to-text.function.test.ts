import { umbHtmlToText } from './html-to-text.function.js';
import { expect } from '@open-wc/testing';

describe('umbHtmlToText', () => {
	it('puts each block element on its own line', () => {
		expect(umbHtmlToText('<h2>Fees</h2><p>Pay <strong>online</strong>.</p><ul><li>One</li><li>Two</li></ul>')).to.equal(
			'Fees\nPay online.\nOne\nTwo',
		);
	});

	it('removes zero-width spaces without splitting words', () => {
		expect(umbHtmlToText(`<p>Econo${String.fromCharCode(0x200b)}mic</p>`)).to.equal('Economic');
	});

	it('collapses whitespace and non-breaking spaces', () => {
		expect(umbHtmlToText('<p>a&nbsp;&nbsp; b\n c</p>')).to.equal('a b c');
	});
});
