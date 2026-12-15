import { http, HttpResponse, delay, isCommonAssetRequest, ws } from 'msw';
import { setupWorker } from 'msw/browser';

// The mock handlers read MSW from a global, which the dev server and WTR load as a script.
window.MockServiceWorker = { setupWorker, http, HttpResponse, delay, isCommonAssetRequest, ws };
