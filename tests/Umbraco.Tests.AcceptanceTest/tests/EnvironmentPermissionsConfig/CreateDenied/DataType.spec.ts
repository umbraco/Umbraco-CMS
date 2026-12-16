import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const dataTypeName = 'LockedDataType';
const dataTypeFolderName = 'LockedDataTypeFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.dataType.goToSection(ConstantHelper.sections.settings);
});

test('cannot open the actions menu of the data types root', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.dataType.isInlineEntityActionVisibleForName('Data Types', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.dataType.isSidebarActionsMenuVisibleForName('Data Types', false);
});

test('cannot create a data type in a data type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.dataType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.dataType.clickActionsMenuForDataType(dataTypeFolderName);

  // Assert
  await umbracoUi.dataType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.dataType.isEntityActionWithNameVisible('Create', false);
});

test('cannot duplicate a data type from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.dataType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.dataType.clickActionsMenuForDataType(dataTypeName);

  // Assert
  await umbracoUi.dataType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.dataType.isEntityActionWithNameVisible('DuplicateTo', false);
});

test('can edit a data type in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.dataType.goToDataType(dataTypeName);

  // Assert
  await umbracoUi.dataType.isSaveButtonEnabled();
  await umbracoUi.dataType.isReadOnlyTagVisible(false);
  await umbracoUi.dataType.isWorkspaceNameEditable();
  await umbracoUi.dataType.isPropertyEditorUiWithNameReadOnly('number', false);
  await umbracoUi.dataType.isReplacePropertyEditorButtonVisible();
});

test('cannot open the create data type workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.dataType.goToWorkspaceRoute('data-type/create/parent/data-type-root/null');

  // Assert
  await umbracoUi.dataType.isEntityDetailForbiddenVisible();
  await umbracoUi.dataType.doesEntityDetailForbiddenHaveText('Not available in this environment');
});

test('cannot create a data type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const dataType = await umbracoApi.dataType.getByName(dataTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.dataType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.dataTypeFolder}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});
  const copyResponse = await umbracoApi.post(`${url}/${dataType.id}/copy`, {target: null});
  const createFolderResponse = await umbracoApi.post(folderUrl, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.DataType.Create');
  expect(copyResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(copyResponse.headers()['umb-denied-permission']).toBe('Umb.DataType.Create');
  expect(createFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createFolderResponse.headers()['umb-denied-permission']).toBe('Umb.DataType.Create');
});
