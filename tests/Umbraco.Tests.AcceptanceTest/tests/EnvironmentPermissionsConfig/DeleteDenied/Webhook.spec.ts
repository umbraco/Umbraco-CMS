import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const webhookName = 'LockedWebhook';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.webhook.goToWebhooks();
});

test('cannot delete a webhook from the webhooks collection from its actions menu', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.webhook.isCollectionActionWithNameVisible('Create');
  await umbracoUi.webhook.isEntityActionVisibleInCollectionRowForName(webhookName, 'Delete', false);
});

test('can edit a webhook in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.webhook.clickTextButtonWithName(webhookName);

  // Assert
  await umbracoUi.webhook.isSaveButtonEnabled();
  await umbracoUi.webhook.isReadOnlyTagVisible(false);
  await umbracoUi.webhook.isWorkspaceNameEditable();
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
