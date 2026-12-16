import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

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

test('cannot delete a data type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.dataType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.dataType.clickActionsMenuForDataType(dataTypeFolderName);

  // Assert
  await umbracoUi.dataType.isEntityActionWithNameVisible('Rename');
  await umbracoUi.dataType.isEntityActionWithNameVisible('Delete', false);
});

test('cannot delete a data type', async ({umbracoUi}) => {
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
