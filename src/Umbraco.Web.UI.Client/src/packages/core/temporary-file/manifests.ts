import { manifests as configManifests } from './config/manifests.js';
import { manifests as storeManifests } from './store/manifests.js';

export const manifests = [...configManifests, ...storeManifests];
