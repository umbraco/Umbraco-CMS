import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const documentTypeName = 'LockedDocumentType';
const documentTypeFolderName = 'LockedDocumentTypeFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.documentType.goToSection(ConstantHelper.sections.settings);
});

test('cannot open the actions menu of the document types root', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.documentType.isInlineEntityActionVisibleForName('Document Types', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.documentType.isSidebarActionsMenuVisibleForName('Document Types', false);
});

test('cannot open the actions menu of a document type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.documentType.clickRootFolderCaretButton();
  await umbracoUi.documentType.isInlineEntityActionVisibleForName(documentTypeFolderName, 'ReloadChildrenOf');

  // Assert
  await umbracoUi.documentType.isSidebarActionsMenuVisibleForName(documentTypeFolderName, false);
});

test('can only export a document type from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.documentType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.documentType.clickActionsMenuForDocumentType(documentTypeName);

  // Assert
  await umbracoUi.documentType.isEntityActionWithNameVisible('Export');
  await umbracoUi.documentType.isEntityActionWithNameVisible('Create', false);
  await umbracoUi.documentType.isEntityActionWithNameVisible('DuplicateTo', false);
  await umbracoUi.documentType.isEntityActionWithNameVisible('MoveTo', false);
  await umbracoUi.documentType.isEntityActionWithNameVisible('Delete', false);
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

test('cannot open the create document type workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.documentType.goToWorkspaceRoute('document-type/create/parent/document-type-root/null/null');

  // Assert
  await umbracoUi.documentType.isEntityDetailForbiddenVisible();
  await umbracoUi.documentType.doesEntityDetailForbiddenHaveText('Not available in this environment');
});
