import { formatCalendarDuration, parseCalendarDuration } from './calendar-duration.function.js';
import { expect } from 'vitest';

describe('parseCalendarDuration', () => {
	const valid: Array<[string, [number, number, number, number], string]> = [
		['P3D', [0, 0, 3, 0], 'P3D'],
		['PT6H', [0, 0, 0, 6], 'PT6H'],
		['P7M5D', [0, 7, 5, 0], 'P7M5D'],
		['P1DT12H', [0, 0, 1, 12], 'P1DT12H'],
		['P1Y2M3DT4H', [1, 2, 3, 4], 'P1Y2M3DT4H'],
		['P1Y', [1, 0, 0, 0], 'P1Y'],
		['P01D', [0, 0, 1, 0], 'P1D'],
		[' P7D ', [0, 0, 7, 0], 'P7D'],
		['P0Y0M0DT0H', [0, 0, 0, 0], 'P0D'],
		['PT0H', [0, 0, 0, 0], 'P0D'],
		['P2147483647D', [0, 0, 2147483647, 0], 'P2147483647D'],
	];

	valid.forEach(([input, [years, months, days, hours], formatted]) => {
		it(`parses ${JSON.stringify(input)} and formats it as ${formatted}`, () => {
			const duration = parseCalendarDuration(input);
			expect(duration).to.deep.equal({ years, months, days, hours });
			expect(formatCalendarDuration(duration!)).to.equal(formatted);
		});
	});

	[
		'PT30M',
		'PT1H30M',
		'PT1S',
		'P1DT',
		'PT1D',
		'P1H',
		'PT1HT1H',
		'P2W',
		'P0.5D',
		'P0,5D',
		'-P1D',
		'P-1D',
		'+P1D',
		'P0001-02-03',
		'P',
		'PT',
		'P5D7M',
		'P1D1Y',
		'P1D1D',
		'P7d',
		'p7D',
		'7D',
		'7d',
		'P7',
		'PD',
		'P1 D',
		'P\u07C0D',
		'P\u0663D',
		'P\uFF13D',
		'P99999999999999999999999999Y',
		'P2147483648D',
		'',
		'   ',
	].forEach((input) => {
		it(`rejects ${JSON.stringify(input)}`, () => {
			expect(parseCalendarDuration(input)).to.be.undefined;
		});
	});
});

describe('formatCalendarDuration', () => {
	it('formats only the parts that are set, in canonical order', () => {
		expect(formatCalendarDuration({ years: 1, months: 0, days: 0, hours: 2 })).to.equal('P1YT2H');
	});

	it('formats zero as P0D', () => {
		expect(formatCalendarDuration({ years: 0, months: 0, days: 0, hours: 0 })).to.equal('P0D');
	});

	[-1, 1.5, 2147483648, Number.NaN].forEach((days) => {
		it(`throws for a part of ${days}`, () => {
			expect(() => formatCalendarDuration({ years: 0, months: 0, days, hours: 0 })).to.throw(RangeError);
		});
	});
});
