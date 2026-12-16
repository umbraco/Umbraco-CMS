import {test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const webhookName = 'LockedWebhook';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.webhook.goToWebhooks();
});

test('cannot delete a webhook from the webhooks collection', async ({umbracoUi}) => {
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
