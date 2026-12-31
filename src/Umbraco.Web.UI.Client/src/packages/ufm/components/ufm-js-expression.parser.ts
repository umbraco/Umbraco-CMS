import { Parser } from '@umbraco-cms/backoffice/external/heximal-expressions';
import type { AstFactory, Expression } from '@umbraco-cms/backoffice/external/heximal-expressions';

/**
 * Parser for UFM expressions, which throws on malformed expressions that would make the base parser loop forever.
 *
 * When a `{` follows the right side of a binary expression, e.g. `a || b {`, the base parser keeps checking the same
 * token without ever consuming it (#25261).
 */
export class UmbUfmJsExpressionParser extends Parser<Expression> {
	#failedMatches = 0;
	#maxFailedMatches: number;

	constructor(expression: string, astFactory: AstFactory<Expression>) {
		super(expression, astFactory);
		// Each open nesting level makes a handful of failed checks before the next token is consumed, and there cannot be
		// more levels than characters. More failed checks in a row than this means that the parser is stuck.
		this.#maxFailedMatches = (expression.length + 1) * 10;
	}

	// eslint-disable-next-line @typescript-eslint/naming-convention -- the name is given by the base parser
	override _matches(...args: Parameters<Parser<Expression>['_matches']>): boolean {
		const matches = super._matches(...args);
		this.#failedMatches = matches ? 0 : this.#failedMatches + 1;

		if (this.#failedMatches > this.#maxFailedMatches) {
			throw new Error('Unexpected token in expression');
		}

		return matches;
	}
}
