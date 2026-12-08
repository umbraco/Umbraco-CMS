/* eslint-disable local-rules/enforce-umbraco-external-imports */
import { readFileSync, writeFile, mkdir, rmSync } from 'fs';
import * as pathModule from 'path';
import * as globModule from 'tiny-glob';
import { optimize } from 'svgo';

const path = pathModule.default;
const getDirName = path.dirname;
const glob = globModule.default;

const moduleDirectory = 'src/packages/core/icon-registry';
const iconsOutputDirectory = `${moduleDirectory}/icons`;
const umbracoSvgDirectory = `${moduleDirectory}/svgs`;
const iconMapJson = `${moduleDirectory}/icon-dictionary.json`;

const lucideSvgDirectory = 'node_modules/lucide-static/icons';
const lucideTagsJson = 'node_modules/lucide-static/tags.json';
// Snapshot of Lucide's per-icon categories metadata (icon-name -> categories[]),
// extracted from https://github.com/lucide-icons/lucide/tree/main/icons.
// Refresh periodically by re-running the snapshot extraction — see PR history.
const lucideCategoriesJson = 'devops/icons/lucide-categories.json';
const simpleIconsSvgDirectory = 'node_modules/simple-icons/icons';
const customSvgDirectory = `${moduleDirectory}/svgs/custom`;

// Lucide group names that should be normalised to our preferred terms.
const groupRenames = {
	'transportation': 'transport',
};

// Case-insensitive dedupe while preserving the order of first occurrence.
const mergeUnique = (...lists) => {
	const seen = new Set();
	const out = [];
	for (const list of lists) {
		if (!Array.isArray(list)) continue;
		for (const value of list) {
			if (typeof value !== 'string') continue;
			const key = value.toLowerCase();
			if (seen.has(key)) continue;
			seen.add(key);
			out.push(value);
		}
	}
	return out;
};

const IS_GITHUB_ACTIONS = process.env.GITHUB_ACTIONS === 'true';

const errors = [];

const run = async () => {
	// Empty output directory:
	rmSync(iconsOutputDirectory, { recursive: true });

	let icons = await collectDictionaryIcons();
	icons = await collectDiskIcons(icons);
	writeIconsToDisk(icons);
	generateJS(icons);
};

const collectDictionaryIcons = async () => {
	const rawData = readFileSync(iconMapJson);
	const fileRaw = rawData.toString();
	const fileJSON = JSON.parse(fileRaw);

	// Lucide's own metadata — merged into curated entries so every Lucide-backed
	// icon benefits from upstream tags/categories without us having to hand-curate
	// each one.
	const lucideTags = JSON.parse(readFileSync(lucideTagsJson).toString());
	const lucideCategories = JSON.parse(readFileSync(lucideCategoriesJson).toString());

	let icons = [];

	// Lucide:
	fileJSON.lucide.forEach((iconDef) => {
		if (iconDef.file && iconDef.name) {
			const path = lucideSvgDirectory + '/' + iconDef.file;

			try {
				const rawData = readFileSync(path);
				// For Lucide icons specially we adjust the icons a bit for them to work in our case: [NL]
				let svg = rawData.toString().replace('  width="24"\n', '');
				svg = svg.replace('  height="24"\n', '');
				svg = svg.replace('stroke-width="2"', 'stroke-width="1.75"');
				const iconFileName = iconDef.name;

				// Merge curated data first (wins on ordering) with Lucide's upstream metadata.
				const lucideKey = iconDef.file.replace(/\.svg$/, '');
				const keywords = mergeUnique(iconDef.keywords, lucideTags[lucideKey]);
				const groups = mergeUnique(iconDef.groups, lucideCategories[lucideKey])
					.map((g) => groupRenames[g] ?? g)
					.filter((g, i, a) => a.indexOf(g) === i);

				const icon = {
					name: iconDef.name,
					hidden: iconDef.legacy ?? iconDef.internal,
					fileName: iconFileName,
					svg,
					output: `${iconsOutputDirectory}/${iconFileName}.ts`,
					keywords,
					groups,
					related: iconDef.related,
					mirrorInRtl: iconDef.mirrorInRtl,
				};

				icons.push(icon);
			} catch {
				errors.push(`[Lucide] Could not load file: '${path}'`);
				console.log(`[Lucide] Could not load file: '${path}'`);
			}
		}
	});

	// SimpleIcons:
	fileJSON.simpleIcons.forEach((iconDef) => {
		if (iconDef.file && iconDef.name) {
			const path = simpleIconsSvgDirectory + '/' + iconDef.file;

			try {
				const rawData = readFileSync(path);
				let svg = rawData.toString();
				const iconFileName = iconDef.name;

				// SimpleIcons need to use fill="currentColor"
				const pattern = /fill=/g;
				if (!pattern.test(svg)) {
					svg = svg.replace(/<path/g, '<path fill="currentColor"');
				}

				const icon = {
					name: iconDef.name,
					legacy: iconDef.legacy,
					fileName: iconFileName,
					svg,
					output: `${iconsOutputDirectory}/${iconFileName}.ts`,
					keywords: iconDef.keywords,
					groups: iconDef.groups,
					related: iconDef.related,
					mirrorInRtl: iconDef.mirrorInRtl,
				};

				icons.push(icon);
			} catch {
				errors.push(`[SimpleIcons] Could not load file: '${path}'`);
				console.log(`[SimpleIcons] Could not load file: '${path}'`);
			}
		}
	});

	// Umbraco:
	fileJSON.umbraco.forEach((iconDef) => {
		if (iconDef.file && iconDef.name) {
			const path = umbracoSvgDirectory + '/' + iconDef.file;

			try {
				const rawData = readFileSync(path);
				const svg = rawData.toString();
				const iconFileName = iconDef.name;

				const icon = {
					name: iconDef.name,
					legacy: iconDef.legacy,
					fileName: iconFileName,
					svg,
					output: `${iconsOutputDirectory}/${iconFileName}.ts`,
					keywords: iconDef.keywords,
					groups: iconDef.groups,
					related: iconDef.related,
					mirrorInRtl: iconDef.mirrorInRtl,
				};

				icons.push(icon);
			} catch {
				errors.push(`[Umbraco] Could not load file: '${path}'`);
				console.log(`[Umbraco] Could not load file: '${path}'`);
			}
		}
	});

	// Custom:
	if (fileJSON['custom']) {
		fileJSON['custom'].forEach((iconDef) => {
			if (iconDef.file && iconDef.name) {
				const path = customSvgDirectory + '/' + iconDef.file;

				try {
					const rawData = readFileSync(path);
					const svg = rawData.toString();
					const iconFileName = iconDef.name;

					const icon = {
						name: iconDef.name,
						legacy: iconDef.legacy,
						fileName: iconFileName,
						svg,
						output: `${iconsOutputDirectory}/${iconFileName}.ts`,
						keywords: iconDef.keywords,
						groups: iconDef.groups,
						related: iconDef.related,
						mirrorInRtl: iconDef.mirrorInRtl,
					};

					icons.push(icon);
				} catch {
					errors.push(`[Custom] Could not load file: '${path}'`);
					console.log(`[Custom] Could not load file: '${path}'`);
				}
			}
		});
	}

	return icons;
};

const collectDiskIcons = async (icons) => {
	const iconPaths = await glob(`${umbracoSvgDirectory}/legacy/icon-*.svg`);

	iconPaths.forEach((path) => {
		const rawData = readFileSync(path);
		const svg = rawData.toString();
		const parsed = pathModule.parse(path);

		if (!parsed) {
			console.log('No match found for: ', path);
			return;
		}

		const SVGFileName = parsed.name;
		const iconFileName = SVGFileName.replace('.svg', '');
		const iconName = iconFileName;

		// Only append not already defined icons:
		if (!icons.find((x) => x.name === iconName)) {
			const icon = {
				name: iconName,
				hidden: true,
				fileName: iconFileName,
				svg,
				output: `${iconsOutputDirectory}/${iconFileName}.ts`,
			};

			icons.push(icon);
		}
	});

	return icons;
};

const writeIconsToDisk = (icons) => {
	icons.forEach((icon) => {
		const svg = icon.svg.replace(/<title\b[^>]*>[\s\S]*?<\/title>/gi, '');
		const optimizedResult = optimize(svg);

		const content = 'export default `' + optimizedResult.data + '`;';

		writeFileWithDir(icon.output, content, (err) => {
			if (err) {
				console.log(err);
			}

			//console.log(`icon: ${icon.name} generated`);
		});
	});
};

const generateJS = (icons) => {
	const JSPath = `${moduleDirectory}/icons.ts`;

	const iconDescriptors = icons.map((icon) => {
		return `{
			name: "${icon.name}",
			${icon.hidden || icon.legacy ? 'hidden: true,' : ''}
			${icon.keywords?.length ? `keywords: ${JSON.stringify(icon.keywords)},` : ''}
			${icon.groups?.length ? `groups: ${JSON.stringify(icon.groups)},` : ''}
			${icon.related?.length ? `related: ${JSON.stringify(icon.related)},` : ''}
			${icon.mirrorInRtl ? 'mirrorInRtl: true,' : ''}
			path: () => import("./icons/${icon.fileName}.js"),
		}`
			.replace(/\t/g, '') // Regex removes white space [NL]
			.replace(/^\s*[\r\n]/gm, ''); // Regex that removes empty lines. [NL]
	});

	const content = `export default [${iconDescriptors.join(',')}];`;

	writeFileWithDir(JSPath, content, (err) => {
		if (err) {
			console.log(err);
		}

		console.log('Icons outputted and Icon Manifests generated!');
	});
};

const writeFileWithDir = (path, contents, cb) => {
	mkdir(getDirName(path), { recursive: true }, function (err) {
		if (err) {
			errors.push(err);
			return cb(err);
		}

		writeFile(path, contents, cb);
	});
};

await run();

if (errors.length > 0) {
	if (IS_GITHUB_ACTIONS) {
		const msg = errors.join('\n');
		console.log(`::error title=Failed to generate all icons::${msg}`);
		process.exit(1);
	} else {
		console.error('Failed to generate all icons, please see the error log');
	}
}
