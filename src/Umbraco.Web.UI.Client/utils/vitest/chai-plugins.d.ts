/// <reference types="chai-a11y-axe" />

// Not semantic-dom-diff's own types: they retype every `equal` as returning a Promise.
declare namespace Chai {
	interface Assertion {
		dom: Assertion;
		lightDom: Assertion;
		shadowDom: Assertion;
	}
}
