import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const partialViewName = 'LockedPartialView.cshtml';
const partialViewFolderName = 'LockedPartialViewFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.partialView.goToSection(ConstantHelper.sections.settings);
});

test('cannot open the actions menu of the partial views root', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.partialView.isInlineEntityActionVisibleForName('Partial Views', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.partialView.isSidebarActionsMenuVisibleForName('Partial Views', false);
});

test('cannot create a partial view in a partial view folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.partialView.clickRootFolderCaretButton();

  // Act
  await umbracoUi.partialView.clickActionsMenuForPartialView(partialViewFolderName);

  // Assert
  await umbracoUi.partialView.isEntityActionWithNameVisible('Delete');
  await umbracoUi.partialView.isEntityActionWithNameVisible('Create', false);
});

test('can edit a partial view in the workspace', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.partialView.clickRootFolderCaretButton();

  // Act
  await umbracoUi.partialView.clickTreeItemWithName(partialViewName);

  // Assert
  await umbracoUi.partialView.isSaveButtonEnabled();
  await umbracoUi.partialView.isReadOnlyTagVisible(false);
  await umbracoUi.partialView.isMonacoEditorEditable();
});

test('cannot open the create partial view workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.partialView.goToWorkspaceRoute('partial-view/create/parent/partial-view-root/null');

  // Assert
  await umbracoUi.partialView.isEntityDetailForbiddenVisible();
  await umbracoUi.partialView.doesEntityDetailForbiddenHaveText('Not available in this environment');
});

test('cannot create a partial view through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.partialView}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.partialViewFolder}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});
  const createFolderResponse = await umbracoApi.post(folderUrl, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.PartialView.Create');
  expect(createFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createFolderResponse.headers()['umb-denied-permission']).toBe('Umb.PartialView.Create');
});
