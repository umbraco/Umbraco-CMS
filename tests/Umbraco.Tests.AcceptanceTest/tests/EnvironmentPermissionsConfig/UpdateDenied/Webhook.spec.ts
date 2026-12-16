import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const webhookName = 'LockedWebhook';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.webhook.goToWebhooks();
});

test('can create and delete webhooks from the webhooks collection', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.webhook.isCollectionActionWithNameVisible('Create');
  await umbracoUi.webhook.isEntityActionVisibleInCollectionRowForName(webhookName, 'Delete');
});

test('cannot edit a webhook in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.webhook.clickTextButtonWithName(webhookName);

  // Assert
  await umbracoUi.webhook.isReadOnlyTagVisible();
  await umbracoUi.webhook.isSaveButtonEnabled(false);
  await umbracoUi.webhook.isWorkspaceNameEditable(false);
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
