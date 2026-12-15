// Renames Mocha's `before(…)` and `after(…)` hooks to `beforeAll(…)` and `afterAll(…)`; method calls like `node.before()` are left alone.
// node devops/vitest-migration/codemods/mocha-hooks.mjs <files...>
import { readFileSync, writeFileSync } from 'node:fs';
import ts from 'typescript';

const RENAMES = { before: 'beforeAll', after: 'afterAll' };
let renamed = 0;
for (const file of process.argv.slice(2)) {
	let source = readFileSync(file, 'utf8');
	const sourceFile = ts.createSourceFile(file, source, ts.ScriptTarget.Latest, true, ts.ScriptKind.TS);
	const edits = [];
	const visit = (node) => {
		if (ts.isCallExpression(node) && ts.isIdentifier(node.expression) && RENAMES[node.expression.text]) {
			edits.push({
				start: node.expression.getStart(sourceFile),
				end: node.expression.getEnd(),
				name: RENAMES[node.expression.text],
			});
		}
		ts.forEachChild(node, visit);
	};
	visit(sourceFile);
	if (!edits.length) continue;
	for (const { start, end, name } of edits.sort((a, b) => b.start - a.start))
		source = `${source.slice(0, start)}${name}${source.slice(end)}`;
	writeFileSync(file, source);
	renamed += edits.length;
}
console.log(`renamed ${renamed}`);
