import {test} from '@umbraco/acceptance-test-helpers';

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
