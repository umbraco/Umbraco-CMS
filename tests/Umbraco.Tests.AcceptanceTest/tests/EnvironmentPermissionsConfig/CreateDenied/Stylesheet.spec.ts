import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const stylesheetName = 'LockedStylesheet.css';
const stylesheetFolderName = 'LockedStylesheetFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.stylesheet.goToSection(ConstantHelper.sections.settings);
});

test('cannot open the actions menu of the stylesheets root', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.stylesheet.isInlineEntityActionVisibleForName('Stylesheets', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.stylesheet.isSidebarActionsMenuVisibleForName('Stylesheets', false);
});

test('cannot create a stylesheet in a stylesheet folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.stylesheet.clickRootFolderCaretButton();

  // Act
  await umbracoUi.stylesheet.clickActionsMenuForStylesheet(stylesheetFolderName);

  // Assert
  await umbracoUi.stylesheet.isEntityActionWithNameVisible('Delete');
  await umbracoUi.stylesheet.isEntityActionWithNameVisible('Create', false);
});

test('can edit a stylesheet in the workspace', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.stylesheet.clickRootFolderCaretButton();

  // Act
  await umbracoUi.stylesheet.clickTreeItemWithName(stylesheetName);

  // Assert
  await umbracoUi.stylesheet.isSaveButtonEnabled();
  await umbracoUi.stylesheet.isReadOnlyTagVisible(false);
  await umbracoUi.stylesheet.isMonacoEditorEditable();
});

test('cannot open the create stylesheet workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.stylesheet.goToWorkspaceRoute('stylesheet/create/parent/stylesheet-root/null');

  // Assert
  await umbracoUi.stylesheet.isEntityDetailForbiddenVisible();
  await umbracoUi.stylesheet.doesEntityDetailForbiddenHaveText('Not available in this environment');
});

test('cannot create a stylesheet through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.stylesheet}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.stylesheetFolder}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});
  const createFolderResponse = await umbracoApi.post(folderUrl, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.Stylesheet.Create');
  expect(createFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createFolderResponse.headers()['umb-denied-permission']).toBe('Umb.Stylesheet.Create');
});
