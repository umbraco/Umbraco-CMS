import {test} from '@umbraco/acceptance-test-helpers';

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
