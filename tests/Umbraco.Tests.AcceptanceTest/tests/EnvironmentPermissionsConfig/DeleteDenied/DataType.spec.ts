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

test('cannot delete a data type folder from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.dataType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.dataType.clickActionsMenuForDataType(dataTypeFolderName);

  // Assert
  await umbracoUi.dataType.isEntityActionWithNameVisible('Rename');
  await umbracoUi.dataType.isEntityActionWithNameVisible('Delete', false);
});

test('cannot delete a data type from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.dataType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.dataType.clickActionsMenuForDataType(dataTypeName);

  // Assert
  await umbracoUi.dataType.isEntityActionWithNameVisible('MoveTo');
  await umbracoUi.dataType.isEntityActionWithNameVisible('Delete', false);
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

test('cannot delete a data type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const dataType = await umbracoApi.dataType.getByName(dataTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.dataType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.dataTypeFolder}`;
  // The environment permissions are checked before a folder is looked up, so a folder that doesn't exist will do.
  const missingFolderId = crypto.randomUUID();

  // Act
  const deleteResponse = await umbracoApi.delete(`${url}/${dataType.id}`);
  const deleteFolderResponse = await umbracoApi.delete(`${folderUrl}/${missingFolderId}`);

  // Assert
  expect(deleteResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteResponse.headers()['umb-denied-permission']).toBe('Umb.DataType.Delete');
  expect(deleteFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteFolderResponse.headers()['umb-denied-permission']).toBe('Umb.DataType.Delete');
});
