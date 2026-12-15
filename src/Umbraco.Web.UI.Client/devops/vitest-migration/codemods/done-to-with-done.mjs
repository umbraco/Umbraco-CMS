// Wraps `(done) => …` test and hook bodies in `withDone(…)`, which keeps Mocha's semantics for errors and repeated calls.
// node devops/vitest-migration/codemods/done-to-with-done.mjs <files...>
import { readFileSync, writeFileSync } from 'node:fs';
import ts from 'typescript';

const HOOKS = new Set(['it', 'test', 'before', 'after', 'beforeEach', 'afterEach', 'beforeAll', 'afterAll']);
const MODULE = '@umbraco-cms/internal/test-utils';

const calleeName = (expression) =>
	ts.isIdentifier(expression)
		? expression.text
		: ts.isPropertyAccessExpression(expression) && ts.isIdentifier(expression.expression)
			? expression.expression.text
			: undefined;

const takesDone = (node) =>
	(ts.isArrowFunction(node) || ts.isFunctionExpression(node)) &&
	node.parameters.length === 1 &&
	node.parameters[0].name.getText() === 'done';

let converted = 0;
const leftovers = [];
for (const file of process.argv.slice(2)) {
	let source = readFileSync(file, 'utf8');
	const sourceFile = ts.createSourceFile(file, source, ts.ScriptTarget.Latest, true, ts.ScriptKind.TS);
	const edits = [];
	const visit = (node) => {
		if (takesDone(node)) {
			const call = node.parent;
			if (ts.isCallExpression(call) && call.arguments.includes(node) && HOOKS.has(calleeName(call.expression))) {
				edits.push({ start: node.getStart(sourceFile), end: node.getEnd() });
			} else {
				const { line } = sourceFile.getLineAndCharacterOfPosition(node.getStart(sourceFile));
				leftovers.push(`${file}:${line + 1}`);
			}
		}
		ts.forEachChild(node, visit);
	};
	visit(sourceFile);
	if (!edits.length) continue;

	for (const { start, end } of edits.sort((a, b) => b.start - a.start)) {
		source = `${source.slice(0, start)}() => withDone(${source.slice(start, end)})${source.slice(end)}`;
	}
	const imports = ts
		.createSourceFile(file, source, ts.ScriptTarget.Latest, true, ts.ScriptKind.TS)
		.statements.filter(ts.isImportDeclaration);
	const existing = imports.find(
		(statement) => statement.moduleSpecifier.text === MODULE && statement.importClause?.namedBindings,
	);
	if (existing) {
		const bindings = existing.importClause.namedBindings;
		const insertAt = bindings.getStart() + 1;
		source = `${source.slice(0, insertAt)} withDone,${source.slice(insertAt)}`;
	} else {
		const insertAt = imports.length ? imports.at(-1).getEnd() : 0;
		source = `${source.slice(0, insertAt)}\nimport { withDone } from '${MODULE}';${source.slice(insertAt)}`;
	}
	writeFileSync(file, source);
	converted += edits.length;
	console.log(`${file}: ${edits.length}`);
}
console.log(`converted ${converted}`);
if (leftovers.length) console.log(`not a test or hook body, left alone:\n${leftovers.join('\n')}`);
