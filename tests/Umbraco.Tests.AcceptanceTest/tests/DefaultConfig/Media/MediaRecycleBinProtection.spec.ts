import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {APIRequestContext, expect} from '@playwright/test';

// Recycle bin protection is enabled by default (Umbraco:CMS:Content:EnableMediaRecycleBinProtection).
const mediaName = 'TestImageForRecycleBinProtection';
let mediaId = '';
let anonymousRequest: APIRequestContext | undefined;

test.beforeEach(async ({umbracoApi, playwright}) => {
  // A new request context inherits the project's signed-in storage state, so it is cleared to request as a site visitor.
  anonymousRequest = await playwright.request.newContext({ignoreHTTPSErrors: true, storageState: {cookies: [], origins: []}});
  await umbracoApi.media.ensureNameNotExists(mediaName);
  mediaId = await umbracoApi.media.createDefaultMediaWithImage(mediaName);
});

test.afterEach(async ({umbracoApi}) => {
  await anonymousRequest?.dispose();
  anonymousRequest = undefined;
  if (mediaId) {
    // Deleting by id also removes the media item when a failed test left it in the recycle bin.
    await umbracoApi.media.delete(mediaId);
    mediaId = '';
  }
});

test('cannot request a trashed media file without being signed in to the back office', async ({umbracoApi, page}) => {
  // Arrange
  const mediaUrl = await umbracoApi.media.getFullMediaUrl(mediaId);
  expect((await anonymousRequest.get(mediaUrl)).status()).toBe(ConstantHelper.statusCodes.ok);

  // Act
  await umbracoApi.media.trashMediaItem(mediaName);

  // Assert
  const trashedMediaUrl = await umbracoApi.media.getFullMediaUrl(mediaId);
  expect(trashedMediaUrl).not.toEqual(mediaUrl);
  expect((await anonymousRequest.get(mediaUrl)).status()).toBe(ConstantHelper.statusCodes.notFound);
  expect((await anonymousRequest.get(trashedMediaUrl)).status()).toBe(ConstantHelper.statusCodes.unauthorized);
  expect((await page.request.get(trashedMediaUrl)).status()).toBe(ConstantHelper.statusCodes.ok);
});

test('can request a restored media file without being signed in to the back office', async ({umbracoApi}) => {
  // Arrange
  const mediaUrl = await umbracoApi.media.getFullMediaUrl(mediaId);
  await umbracoApi.media.trashMediaItem(mediaName);

  // Act
  await umbracoApi.media.restoreMediaItem(mediaId);

  // Assert
  expect(await umbracoApi.media.getFullMediaUrl(mediaId)).toEqual(mediaUrl);
  expect((await anonymousRequest.get(mediaUrl)).status()).toBe(ConstantHelper.statusCodes.ok);
});
