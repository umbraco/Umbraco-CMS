import { stripSlash } from './router-slot/util.js';
import { umbUrlPatternToString, type UmbUrlParametersRecord } from '@umbraco-cms/backoffice/utils';

/**
 * Creates a function that builds an absolute route path from the given path pattern.
 * The function logs a warning if a `:name` segment of the pattern has no value, and leaves that segment in the path.
 * @param {string} path - The path pattern to build from.
 * @returns {(params: UmbUrlParametersRecord | null) => string} A function that generates the path from a set of params.
 */
export function umbGenerateRoutePathBuilder(path: string) {
	const paramNames = path
		.split('/')
		.filter((segment) => segment.startsWith(':'))
		.map((segment) => segment.slice(1));

	return (params: UmbUrlParametersRecord | null) => {
		const missing = paramNames.filter((name) => params?.[name] === undefined);
		if (missing.length > 0) {
			console.warn(`Missing route parameter(s) "${missing.join('", "')}" for the path "${path}".`);
		}

		return '/' + stripSlash(umbUrlPatternToString(path, params)) + '/';
	};
}

/**
 * @deprecated Use `umbGenerateRoutePathBuilder` instead.
 */
export { umbGenerateRoutePathBuilder as umbCreateRoutePathBuilder };
