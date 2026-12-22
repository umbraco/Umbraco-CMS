/**
 * A calendar duration of years, months, days and hours.
 */
export interface UmbCalendarDuration {
	years: number;
	months: number;
	days: number;
	hours: number;
}

const MAX_PART = 2147483647;
const PARTS = ['years', 'months', 'days', 'hours'] as const;
const DESIGNATORS = 'YMDH';
const HOURS = DESIGNATORS.length - 1;

/**
 * Parses an ISO 8601 duration of years, months, days and hours, such as `P1Y6M` or `P1DT12H`. The designators are upper
 * case and come in that order, each at most once, with hours after `T`; minutes, seconds, weeks, fractions and signs are
 * not supported.
 * @param {string} value The duration to parse.
 * @returns {UmbCalendarDuration | undefined} The parts, or `undefined` if the value is not a supported duration.
 */
export function parseCalendarDuration(value: string): UmbCalendarDuration | undefined {
	const text = value.trim();
	if (text.length < 2 || text[0] !== 'P') return undefined;

	const duration: UmbCalendarDuration = { years: 0, months: 0, days: 0, hours: 0 };
	let nextPart = 0;
	let inTime = false;
	let index = 1;
	while (index < text.length) {
		if (text[index] === 'T') {
			if (inTime || index === text.length - 1) return undefined;
			inTime = true;
			nextPart = HOURS;
			index++;
			continue;
		}

		let end = index;
		while (end < text.length && text[end] >= '0' && text[end] <= '9') end++;
		if (end === index || end === text.length) return undefined;

		const part = DESIGNATORS.indexOf(text[end], nextPart);
		if (part < 0 || (part === HOURS) !== inTime) return undefined;

		const amount = Number(text.slice(index, end));
		if (amount > MAX_PART) return undefined;

		duration[PARTS[part]] = amount;
		nextPart = part + 1;
		index = end + 1;
	}

	return duration;
}

/**
 * Formats a calendar duration as an ISO 8601 duration with the parts that are not zero, in canonical order; zero is `P0D`.
 * @param {UmbCalendarDuration} duration The duration to format.
 * @returns {string} The ISO 8601 duration.
 */
export function formatCalendarDuration(duration: UmbCalendarDuration): string {
	let text = '';
	PARTS.forEach((part, index) => {
		const value = duration[part];
		if (!Number.isInteger(value) || value < 0 || value > MAX_PART) {
			throw new RangeError(`The ${part} of a calendar duration must be a whole number from 0 to ${MAX_PART}.`);
		}

		if (value !== 0) text += `${index === HOURS ? 'T' : ''}${value}${DESIGNATORS[index]}`;
	});

	return text ? `P${text}` : 'P0D';
}
