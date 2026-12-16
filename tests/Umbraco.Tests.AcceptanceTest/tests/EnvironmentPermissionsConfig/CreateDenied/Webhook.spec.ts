import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const webhookName = 'LockedWebhook';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.webhook.goToWebhooks();
});

test('cannot create a webhook from the webhooks collection', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.webhook.isEntityActionVisibleInCollectionRowForName(webhookName, 'Delete');
  await umbracoUi.webhook.isCollectionActionWithNameVisible('Create', false);
});

test('can edit a webhook in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.webhook.clickTextButtonWithName(webhookName);

  // Assert
  await umbracoUi.webhook.isSaveButtonEnabled();
  await umbracoUi.webhook.isReadOnlyTagVisible(false);
  await umbracoUi.webhook.isWorkspaceNameEditable();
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
