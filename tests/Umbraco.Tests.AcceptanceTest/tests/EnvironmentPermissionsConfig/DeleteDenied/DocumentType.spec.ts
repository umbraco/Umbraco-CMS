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

test('cannot delete a document type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.documentType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.documentType.clickActionsMenuForDocumentType(documentTypeFolderName);

  // Assert
  await umbracoUi.documentType.isEntityActionWithNameVisible('Rename');
  await umbracoUi.documentType.isEntityActionWithNameVisible('Delete', false);
});

test('cannot delete a document type', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.documentType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.documentType.clickActionsMenuForDocumentType(documentTypeName);

  // Assert
  await umbracoUi.documentType.isEntityActionWithNameVisible('MoveTo');
  await umbracoUi.documentType.isEntityActionWithNameVisible('Delete', false);
});

test('can edit a document type in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.documentType.goToDocumentType(documentTypeName);

  // Assert
  await umbracoUi.documentType.isSaveButtonEnabled();
  await umbracoUi.documentType.isReadOnlyTagVisible(false);
  await umbracoUi.documentType.isWorkspaceNameEditable();
  await umbracoUi.documentType.isPropertyTypeEditable('LockedProperty');
});
