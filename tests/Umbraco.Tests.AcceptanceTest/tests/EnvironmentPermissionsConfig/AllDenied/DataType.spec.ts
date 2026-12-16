import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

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

test('cannot open the actions menu of a data type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.dataType.clickRootFolderCaretButton();
  await umbracoUi.dataType.isInlineEntityActionVisibleForName(dataTypeFolderName, 'ReloadChildrenOf');

  // Assert
  await umbracoUi.dataType.isSidebarActionsMenuVisibleForName(dataTypeFolderName, false);
});

test('cannot open the actions menu of a data type', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.dataType.clickRootFolderCaretButton();
  await umbracoUi.dataType.isInlineEntityActionVisibleForName(dataTypeFolderName, 'ReloadChildrenOf');

  // Assert
  await umbracoUi.dataType.isSidebarActionsMenuVisibleForName(dataTypeName, false);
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

test('cannot open the create data type workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.dataType.goToWorkspaceRoute('data-type/create/parent/data-type-root/null');

  // Assert
  await umbracoUi.dataType.isEntityDetailForbiddenVisible();
  await umbracoUi.dataType.doesEntityDetailForbiddenHaveText('Not available in this environment');
});
