#!/usr/bin/env node
// Validates the agent knowledge graph: CLAUDE.md routers, the docs/ folders beside them, and .claude/skills.
//
// Usage: node build/check-markdown-links.mjs [--fail-on-unreachable]
//
// Errors (exit code 1): broken relative links or anchors, backticked .md paths that do not exist,
// backticked skill names that match no SKILL.md, section-number references (§3),
// unclosed code fences.
// Warnings: files not reachable from the root CLAUDE.md (an error with --fail-on-unreachable),
// routers over 200 lines, other files over 400 lines.

import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync } from 'node:fs';
import path from 'node:path';

const ROUTER_LINE_LIMIT = 200;
const DOC_LINE_LIMIT = 400;
const ROOT_ROUTER = 'CLAUDE.md';

const failOnUnreachable = process.argv.includes('--fail-on-unreachable');
const repoRoot = execFileSync('git', ['rev-parse', '--show-toplevel'], { encoding: 'utf8' }).trim();

const trackedFiles = execFileSync('git', ['ls-files', '-z', '--cached', '--others', '--exclude-standard'], {
	cwd: repoRoot,
	encoding: 'utf8',
	maxBuffer: 256 * 1024 * 1024,
})
	.split('\0')
	.filter((file) => file && existsSync(path.join(repoRoot, file)));
const trackedSet = new Set(trackedFiles);
const trackedDirs = new Set();
for (const file of trackedFiles) {
	let dir = path.posix.dirname(file);
	while (dir !== '.' && !trackedDirs.has(dir)) {
		trackedDirs.add(dir);
		dir = path.posix.dirname(dir);
	}
}

const isRouter = (file) => path.posix.basename(file) === 'CLAUDE.md';
const routerDirs = new Set(trackedFiles.filter(isRouter).map((f) => path.posix.dirname(f)));

function isInScope(file) {
	if (!file.endsWith('.md')) return false;
	if (isRouter(file)) return true;
	// Eval fixtures are run against a skill by a harness, never loaded as agent knowledge.
	if (/(^|\/)\.claude\/skills\/[^/]+\/evals\//.test(file)) return false;
	if (/(^|\/)\.claude\/skills\//.test(file)) return true;
	// Topic docs: <dir>/docs/**/*.md where <dir> holds a CLAUDE.md.
	const match = file.match(/^(.*?)(?:^|\/)docs\//);
	if (match) {
		const owner = match[1] === '' ? '.' : match[1];
		return routerDirs.has(owner);
	}
	return false;
}

const scopeFiles = trackedFiles.filter(isInScope).sort();

const errors = [];
const warnings = [];
const report = (list, file, line, message) => list.push(`${file}${line ? `:${line}` : ''}: ${message}`);

// --- Parsing -----------------------------------------------------------------------------------

const parsed = new Map();

function parse(file) {
	if (parsed.has(file)) return parsed.get(file);
	const lines = readFileSync(path.join(repoRoot, file), 'utf8').split(/\r?\n/);
	const proseLines = []; // [lineNumber, text] outside fenced code
	const headings = [];
	let fence = null;
	let fenceStart = 0;
	const suspectFences = []; // [openedAt, line] where a fence with a language tag appears inside an open fence

	lines.forEach((text, index) => {
		const lineNumber = index + 1;
		const fenceMatch = text.match(/^\s{0,3}(`{3,}|~{3,})(.*)$/);
		if (fenceMatch) {
			const marker = fenceMatch[1];
			if (!fence) {
				fence = marker;
				fenceStart = lineNumber;
				return;
			}
			if (marker[0] === fence[0] && marker.length >= fence.length) {
				if (fenceMatch[2].trim() === '') {
					fence = null;
					return;
				}
				suspectFences.push([fenceStart, lineNumber]);
			}
		}
		if (fence) return;
		proseLines.push([lineNumber, text]);
		const heading = text.match(/^\s{0,3}#{1,6}\s+(.*?)\s*#*\s*$/);
		if (heading) headings.push(heading[1]);
	});

	const result = { lines, proseLines, headings, unclosedFence: fence ? fenceStart : 0, suspectFences };
	parsed.set(file, result);
	return result;
}

function githubSlug(heading) {
	return heading
		.replace(/<[^>]+>/g, '')
		.replace(/!?\[([^\]]*)\]\([^)]*\)/g, '$1')
		.replace(/`/g, '')
		.toLowerCase()
		.trim()
		.replace(/[^\p{L}\p{N}\s_-]/gu, '')
		.replace(/\s/g, '-');
}

const anchorCache = new Map();

function anchorsOf(file) {
	if (anchorCache.has(file)) return anchorCache.get(file);
	const { headings, lines } = parse(file);
	const anchors = new Set();
	const counts = new Map();
	for (const heading of headings) {
		const slug = githubSlug(heading);
		const seen = counts.get(slug) ?? 0;
		anchors.add(seen === 0 ? slug : `${slug}-${seen}`);
		counts.set(slug, seen + 1);
	}
	for (const text of lines) {
		for (const m of text.matchAll(/<a\s+(?:name|id)="([^"]+)"/g)) anchors.add(m[1].toLowerCase());
	}
	anchorCache.set(file, anchors);
	return anchors;
}

// --- Skills ------------------------------------------------------------------------------------

const skillsByName = new Map();
for (const file of trackedFiles.filter((f) => /(^|\/)\.claude\/skills\/[^/]+\/SKILL\.md$/.test(f))) {
	const name = parse(file).lines.join('\n').match(/^---[\s\S]*?^name:\s*["']?([^"'\n]+?)["']?\s*$/m)?.[1];
	skillsByName.set(name ?? path.posix.basename(path.posix.dirname(file)), file);
}

// --- Resolution --------------------------------------------------------------------------------

function existsExact(target) {
	return trackedSet.has(target) || trackedDirs.has(target) || target === '.';
}

function safeDecodeURI(target) {
	try {
		return decodeURI(target);
	} catch {
		return target;
	}
}

function resolveLink(fromFile, target) {
	const clean = safeDecodeURI(target);
	const joined = clean.startsWith('/')
		? path.posix.normalize(clean.slice(1))
		: path.posix.normalize(path.posix.join(path.posix.dirname(fromFile), clean));
	return joined.replace(/\/$/, '') || '.';
}

const edges = new Map(scopeFiles.map((f) => [f, new Set()]));
const addEdge = (from, to) => {
	if (to.endsWith('.md')) edges.get(from).add(to);
};

function checkTarget(file, lineNumber, rawTarget, description) {
	const [targetPath, anchor] = rawTarget.split('#');
	const resolved = targetPath === '' ? file : resolveLink(file, targetPath);
	if (!existsExact(resolved)) {
		report(errors, file, lineNumber, `${description} "${rawTarget}" does not resolve (${resolved})`);
		return;
	}
	addEdge(file, resolved);
	if (anchor && resolved.endsWith('.md') && !anchorsOf(resolved).has(anchor.toLowerCase())) {
		report(errors, file, lineNumber, `${description} "${rawTarget}": no heading with anchor #${anchor} in ${resolved}`);
	}
}

const isExternal = (target) => /^[a-z][a-z0-9+.-]*:/i.test(target) || target.startsWith('//');

for (const file of scopeFiles) {
	const { proseLines, lines, unclosedFence, suspectFences } = parse(file);

	if (unclosedFence) report(errors, file, unclosedFence, 'code fence opened here is never closed');
	for (const [openedAt, lineNumber] of suspectFences) {
		report(errors, file, openedAt, `code fence opened here is still open at line ${lineNumber}, where a new fenced block starts`);
	}

	const limit = isRouter(file) ? ROUTER_LINE_LIMIT : DOC_LINE_LIMIT;
	if (lines.length > limit) {
		report(warnings, file, 0, `${lines.length} lines (target for ${isRouter(file) ? 'a router' : 'a doc'} is ${limit})`);
	}

	for (const [lineNumber, rawText] of proseLines) {
		const text = rawText.replace(/``[^`]+``/g, '');
		const textWithoutCode = text.replace(/`[^`]*`/g, '');

		for (const m of textWithoutCode.matchAll(/!?\[(?:[^\][]|\[[^\]]*\])*\]\(\s*<?([^)\s>]+)>?(?:\s+["'][^"']*["'])?\s*\)/g)) {
			if (!isExternal(m[1])) checkTarget(file, lineNumber, m[1], 'link');
		}

		if (/§\s?\d/.test(textWithoutCode)) {
			report(errors, file, lineNumber, 'section-number reference (§N); link to the heading anchor instead');
		}

		const reference = textWithoutCode.match(/^\s{0,3}\[[^\]]+\]:\s*<?(\S+?)>?(?:\s|$)/);
		if (reference && !isExternal(reference[1])) checkTarget(file, lineNumber, reference[1], 'reference link');

		for (const m of text.matchAll(/`([^`\s]+\.md)(#[^`\s]*)?`/g)) {
			const candidate = m[1];
			if (/[*{}<>~()[\]]/.test(candidate) || !candidate.includes('/')) continue;
			if (candidate.startsWith('/') && !existsExact(candidate.split('/')[1])) continue;
			const fromFile = resolveLink(file, candidate);
			const fromRoot = path.posix.normalize(candidate.replace(/^\//, ''));
			const resolved = [fromFile, fromRoot].find(existsExact);
			if (resolved) addEdge(file, resolved);
			else report(errors, file, lineNumber, `path \`${candidate}\` does not exist (relative to this file or the repository root)`);
		}

		for (const m of text.matchAll(/`\/?([a-z0-9][a-z0-9:-]*)`\s+skill\b/g)) {
			const skillFile = skillsByName.get(m[1]);
			if (skillFile) addEdge(file, skillFile);
			else report(errors, file, lineNumber, `no skill named "${m[1]}"`);
		}
	}
}

// --- Reachability ------------------------------------------------------------------------------

const reached = new Set([ROOT_ROUTER]);
const queue = [ROOT_ROUTER];
while (queue.length) {
	for (const next of edges.get(queue.shift()) ?? []) {
		if (!reached.has(next) && edges.has(next)) {
			reached.add(next);
			queue.push(next);
		}
	}
}
for (const file of scopeFiles) {
	if (!reached.has(file)) {
		report(failOnUnreachable ? errors : warnings, file, 0, `not reachable by links from ${ROOT_ROUTER}`);
	}
}

// --- Output ------------------------------------------------------------------------------------

const print = (label, list) => {
	if (!list.length) return;
	console.log(`\n${label} (${list.length}):`);
	for (const entry of list) console.log(`  ${entry}`);
};
print('Warnings', warnings);
print('Errors', errors);
console.log(`\nChecked ${scopeFiles.length} files: ${errors.length} error(s), ${warnings.length} warning(s).`);
process.exit(errors.length ? 1 : 0);
