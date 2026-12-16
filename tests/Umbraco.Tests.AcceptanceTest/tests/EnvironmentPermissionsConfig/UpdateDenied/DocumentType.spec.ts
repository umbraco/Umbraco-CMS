import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const documentTypeName = 'LockedDocumentType';
const documentTypeFolderName = 'LockedDocumentTypeFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.documentType.goToSection(ConstantHelper.sections.settings);
});

test('can create a document type from the document types root', async ({umbracoUi}) => {
  // Act
  await umbracoUi.documentType.clickActionsMenuAtRoot();

  // Assert
  await umbracoUi.documentType.isEntityActionWithNameVisible('Create');
});

test('cannot rename a document type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.documentType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.documentType.clickActionsMenuForDocumentType(documentTypeFolderName);

  // Assert
  await umbracoUi.documentType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.documentType.isEntityActionWithNameVisible('Rename', false);
});

test('cannot move a document type', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.documentType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.documentType.clickActionsMenuForDocumentType(documentTypeName);

  // Assert
  await umbracoUi.documentType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.documentType.isEntityActionWithNameVisible('MoveTo', false);
});

test('cannot edit a document type in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.documentType.goToDocumentType(documentTypeName);

  // Assert
  await umbracoUi.documentType.isReadOnlyTagVisible();
  await umbracoUi.documentType.isSaveButtonEnabled(false);
  await umbracoUi.documentType.isWorkspaceNameEditable(false);
  await umbracoUi.documentType.isPropertyTypeEditable('LockedProperty', false);
  await umbracoUi.documentType.isAddPropertyButtonVisible(false);
});
