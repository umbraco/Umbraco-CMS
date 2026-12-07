import { treeHandlers } from './tree.handlers.js';
import { treeV2Handlers } from './tree-v2.handlers.js';
import { folderHandlers } from './folder.handlers.js';
import { detailHandlers } from './detail.handlers.js';
import { itemHandlers } from './item.handlers.js';
import { importExportHandlers } from './import-export.handlers.js';
import { uploadHandlers } from './upload.handlers.js';
import { moveHandlers } from './move.handlers.js';

export const handlers = [
	...treeHandlers,
	...treeV2Handlers,
	...folderHandlers,
	...itemHandlers,
	...uploadHandlers,
	...importExportHandlers,
	...detailHandlers,
	...moveHandlers,
];
