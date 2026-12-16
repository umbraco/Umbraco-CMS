import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const dataTypeName = 'LockedDataType';
const dataTypeFolderName = 'LockedDataTypeFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.dataType.goToSection(ConstantHelper.sections.settings);
});

test('can create a data type from the data types root', async ({umbracoUi}) => {
  // Act
  await umbracoUi.dataType.clickActionsMenuAtRoot();

  // Assert
  await umbracoUi.dataType.isEntityActionWithNameVisible('Create');
});

test('cannot rename a data type folder from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.dataType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.dataType.clickActionsMenuForDataType(dataTypeFolderName);

  // Assert
  await umbracoUi.dataType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.dataType.isEntityActionWithNameVisible('Rename', false);
});

test('cannot move a data type from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.dataType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.dataType.clickActionsMenuForDataType(dataTypeName);

  // Assert
  await umbracoUi.dataType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.dataType.isEntityActionWithNameVisible('MoveTo', false);
});

test('cannot edit a data type in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.dataType.goToDataType(dataTypeName);

  // Assert
  await umbracoUi.dataType.isReadOnlyTagVisible();
  await umbracoUi.dataType.isSaveButtonEnabled(false);
  await umbracoUi.dataType.isWorkspaceNameEditable(false);
  await umbracoUi.dataType.isPropertyEditorUiWithNameReadOnly('number');
  await umbracoUi.dataType.isReplacePropertyEditorButtonVisible(false);
});

test('cannot update a data type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const dataType = await umbracoApi.dataType.getByName(dataTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.dataType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.dataTypeFolder}`;
  // The environment permissions are checked before a folder is looked up, so a folder that doesn't exist will do.
  const missingFolderId = crypto.randomUUID();

  // Act
  const updateResponse = await umbracoApi.put(`${url}/${dataType.id}`, dataType);
  const moveResponse = await umbracoApi.put(`${url}/${dataType.id}/move`, {target: null});
  const renameFolderResponse = await umbracoApi.put(`${folderUrl}/${missingFolderId}`, {name: 'Renamed'});

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.DataType.Update');
  expect(moveResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(moveResponse.headers()['umb-denied-permission']).toBe('Umb.DataType.Update');
  expect(renameFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(renameFolderResponse.headers()['umb-denied-permission']).toBe('Umb.DataType.Update');
});
