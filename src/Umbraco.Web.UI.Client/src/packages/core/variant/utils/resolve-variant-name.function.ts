export interface UmbNamedVariantLike {
	culture: string | null;
	segment?: string | null;
	name?: string | null;
}

/**
 * Gets the name to display for an item, from its variant in the display culture, falling back to its variant in the
 * fallback culture, then to any of its variants with a name. A fallback name is shown in parentheses.
 * @param {UmbNamedVariantLike | undefined} variant - The variant in the display culture
 * @param {UmbNamedVariantLike | undefined} fallbackVariant - The variant in the fallback culture
 * @param {Array<UmbNamedVariantLike>} variants - All the variants of the item
 * @returns {string} The name to display
 */
export function umbGetVariantDisplayName(
	variant: UmbNamedVariantLike | undefined,
	fallbackVariant: UmbNamedVariantLike | undefined,
	variants: Array<UmbNamedVariantLike>,
): string {
	if (variant?.name) {
		return variant.name;
	}

	const fallbackName = fallbackVariant?.name || variants.find((x) => x.name)?.name;
	return fallbackName ? `(${fallbackName})` : '(Untitled)';
}

/**
 * Resolves the name to display for an item from its variants, for a display culture and a fallback culture.
 * Invariant items use their invariant variant; see {@link umbGetVariantDisplayName} for the fallbacks.
 * @param {Array<UmbNamedVariantLike> | undefined} variants - The variants of the item
 * @param {string | null} [displayCulture] - The culture to resolve the name for
 * @param {string | null} [fallbackCulture] - The culture to fall back to if the display culture has no name
 * @returns {string} The name to display
 */
export function umbResolveVariantName(
	variants: Array<UmbNamedVariantLike> | undefined,
	displayCulture?: string | null,
	fallbackCulture?: string | null,
): string {
	if (!variants?.length) {
		return '(Untitled)';
	}

	if (variants[0].culture === null) {
		return umbGetVariantDisplayName(
			variants.find((x) => x.culture === null && !x.segment),
			undefined,
			variants,
		);
	}

	return umbGetVariantDisplayName(
		displayCulture ? variants.find((x) => x.culture === displayCulture && !x.segment) : undefined,
		fallbackCulture ? variants.find((x) => x.culture === fallbackCulture && !x.segment) : undefined,
		variants,
	);
}
