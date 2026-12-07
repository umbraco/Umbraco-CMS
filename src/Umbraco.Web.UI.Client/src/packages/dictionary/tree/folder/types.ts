import type { UmbDictionaryTreeItemModel } from '../types.js';
import type { UMB_DICTIONARY_FOLDER_ENTITY_TYPE } from './entity.js';

export interface UmbDictionaryFolderTreeItemModel extends UmbDictionaryTreeItemModel {
	entityType: typeof UMB_DICTIONARY_FOLDER_ENTITY_TYPE;
}
