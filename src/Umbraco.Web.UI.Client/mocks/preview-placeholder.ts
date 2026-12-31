const GUID_PATH = /^\/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\/?$/i;

/**
 * The preview app loads the website into an iframe at `/{documentId}`. The mock backoffice has no website,
 * so that page load is answered with a placeholder instead of a second copy of the backoffice.
 * Call only from inside an iframe.
 * @returns {boolean} True when the current page is the preview page and the placeholder was rendered.
 */
export function renderPreviewPlaceholder(): boolean {
	if (!GUID_PATH.test(window.location.pathname)) return false;

	const params = new URLSearchParams(window.location.search);
	const facts: Array<[string, string]> = [
		['Document', window.location.pathname.replaceAll('/', '')],
		['Culture', params.get('culture') || '(invariant)'],
		['Segment', params.get('segment') || '(none)'],
	];

	document.title = 'Website preview';
	document.body.style.cssText =
		'margin:0;display:flex;align-items:center;justify-content:center;min-height:100vh;font-family:system-ui,sans-serif;background:#f3f3f5;color:#303033;';

	const card = document.createElement('div');
	card.style.cssText = 'max-width:32rem;padding:2rem;text-align:center;';

	const heading = document.createElement('h1');
	heading.textContent = 'Website preview';
	heading.style.cssText = 'margin:0 0 0.5rem;font-size:1.5rem;';

	const note = document.createElement('p');
	note.textContent = 'The mock backoffice has no website. This placeholder stands in for the page.';
	note.style.cssText = 'margin:0 0 1.5rem;';

	const list = document.createElement('dl');
	list.style.cssText = 'display:grid;grid-template-columns:auto 1fr;gap:0.25rem 1rem;margin:0;text-align:left;';

	for (const [label, value] of facts) {
		const term = document.createElement('dt');
		term.textContent = label;
		term.style.fontWeight = 'bold';
		const description = document.createElement('dd');
		description.textContent = value;
		description.style.cssText = 'margin:0;word-break:break-all;';
		list.append(term, description);
	}

	card.append(heading, note, list);
	document.body.replaceChildren(card);
	return true;
}
