import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const webhookName = 'LockedWebhook';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.webhook.goToWebhooks();
});

test('cannot create or delete a webhook from the webhooks collection', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.webhook.isWebhookNameVisible(webhookName);
  // The document types root shows its reload action inline only once Create is denied, so the environment permissions have been applied.
  await umbracoUi.webhook.isInlineEntityActionVisibleForName('Document Types', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.webhook.isCollectionActionWithNameVisible('Create', false);
  await umbracoUi.webhook.isEntityActionVisibleInCollectionRowForName(webhookName, 'Delete', false);
});

test('cannot edit a webhook in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.webhook.clickTextButtonWithName(webhookName);

  // Assert
  await umbracoUi.webhook.isReadOnlyTagVisible();
  await umbracoUi.webhook.isSaveButtonEnabled(false);
  await umbracoUi.webhook.isWorkspaceNameEditable(false);
});

test('cannot open the create webhook workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.webhook.goToWorkspaceRoute('webhook/create');

  // Assert
  await umbracoUi.webhook.isEntityDetailForbiddenVisible();
  await umbracoUi.webhook.doesEntityDetailForbiddenHaveText('Not available in this environment');
});

test('cannot create a webhook through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.webhook}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.Webhook.Create');
});

test('cannot update a webhook through the Management API', async ({umbracoApi}) => {
  // Arrange
  const webhook = await umbracoApi.webhook.getByName(webhookName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.webhook}`;

  // Act
  const updateResponse = await umbracoApi.put(`${url}/${webhook.id}`, webhook);

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.Webhook.Update');
});

test('cannot delete a webhook through the Management API', async ({umbracoApi}) => {
  // Arrange
  const webhook = await umbracoApi.webhook.getByName(webhookName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.webhook}`;

  // Act
  const deleteResponse = await umbracoApi.delete(`${url}/${webhook.id}`);

  // Assert
  expect(deleteResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteResponse.headers()['umb-denied-permission']).toBe('Umb.Webhook.Delete');
});
