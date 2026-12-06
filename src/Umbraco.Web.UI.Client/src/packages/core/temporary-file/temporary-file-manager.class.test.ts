import { UmbTemporaryFileManager } from './temporary-file-manager.class.js';
import { UmbTemporaryFileRepository } from './temporary-file.repository.js';
import { UmbTemporaryFileConfigStore } from './config/config.store.js';
import { UmbTemporaryFileStore } from './store/temporary-file.store.js';
import { TemporaryFileStatus } from './types.js';
import { expect } from '@open-wc/testing';
import { UmbControllerHostElementMixin } from '@umbraco-cms/backoffice/controller-api';
import { customElement } from '@umbraco-cms/backoffice/external/lit';
import { UmbId } from '@umbraco-cms/backoffice/id';
import { UmbNotificationContext } from '@umbraco-cms/backoffice/notification';

@customElement('umb-test-temporary-file-manager-host')
class UmbTestTemporaryFileManagerHostElement extends UmbControllerHostElementMixin(HTMLElement) {
	readonly store = new UmbTemporaryFileStore(this);

	constructor() {
		super();
		new UmbTemporaryFileConfigStore(this);
		new UmbNotificationContext(this);
	}
}

describe('UmbTemporaryFileManager', () => {
	const originalUpload = UmbTemporaryFileRepository.prototype.upload;
	let host: UmbTestTemporaryFileManagerHostElement;
	let manager: UmbTemporaryFileManager;

	before(() => {
		// Uploads are sent with XMLHttpRequest to report progress, which the mocked API doesn't intercept.
		UmbTemporaryFileRepository.prototype.upload = async () => ({});
	});

	after(() => {
		UmbTemporaryFileRepository.prototype.upload = originalUpload;
	});

	beforeEach(() => {
		host = new UmbTestTemporaryFileManagerHostElement();
		document.body.appendChild(host);
		manager = new UmbTemporaryFileManager(host);
	});

	afterEach(() => {
		document.body.innerHTML = '';
	});

	it('keeps the file of a completed upload in the temporary file store', async () => {
		const file = new File(['image'], 'image.png', { type: 'image/png' });
		const temporaryUnique = UmbId.new();

		const result = await manager.uploadOne({ temporaryUnique, file });

		expect(result.status).to.equal(TemporaryFileStatus.SUCCESS);
		expect(host.store.getFile(temporaryUnique)).to.equal(file);
	});

	it('does not keep the file of a rejected upload', async () => {
		const file = new File(['program'], 'program.exe');
		const temporaryUnique = UmbId.new();

		const result = await manager.uploadOne({ temporaryUnique, file });

		expect(result.status).to.equal(TemporaryFileStatus.ERROR);
		expect(host.store.getFile(temporaryUnique)).to.be.undefined;
	});
});
