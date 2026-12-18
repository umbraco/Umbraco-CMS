import { umbracoPath } from '@umbraco-cms/backoffice/utils';

const { http, HttpResponse, ws } = window.MockServiceWorker;

const HUB_PATH = '/umbraco/PreviewHub';
const RECORD_SEPARATOR = '\x1e';
const PING_MESSAGE = `{"type":6}${RECORD_SEPARATOR}`;
const PING_INTERVAL_MS = 15000;

const previewHub = ws.link(`*${HUB_PATH}`);

export const handlers = [
	http.delete(umbracoPath('/preview'), () => new HttpResponse(null, { status: 200 })),

	http.post(`${HUB_PATH}/negotiate`, () => {
		return HttpResponse.json({
			negotiateVersion: 1,
			connectionId: 'mock-preview-connection-id',
			connectionToken: 'mock-preview-connection-token',
			availableTransports: [{ transport: 'WebSockets', transferFormats: ['Text', 'Binary'] }],
		});
	}),

	previewHub.addEventListener('connection', ({ client }) => {
		const pingInterval = setInterval(() => client.send(PING_MESSAGE), PING_INTERVAL_MS);

		client.addEventListener('message', (event) => {
			if (typeof event.data === 'string' && event.data.includes('"protocol"')) {
				client.send(`{}${RECORD_SEPARATOR}`);
			}
		});

		client.addEventListener('close', () => {
			clearInterval(pingInterval);
		});
	}),
];
