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

test('cannot create a document type in a document type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.documentType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.documentType.clickActionsMenuForDocumentType(documentTypeFolderName);

  // Assert
  await umbracoUi.documentType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.documentType.isEntityActionWithNameVisible('Create', false);
});

test('cannot create or duplicate from a document type', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.documentType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.documentType.clickActionsMenuForDocumentType(documentTypeName);

  // Assert
  await umbracoUi.documentType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.documentType.isEntityActionWithNameVisible('Create', false);
  await umbracoUi.documentType.isEntityActionWithNameVisible('DuplicateTo', false);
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

test('cannot open the create document type workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.documentType.goToWorkspaceRoute('document-type/create/parent/document-type-root/null/null');

  // Assert
  await umbracoUi.documentType.isEntityDetailForbiddenVisible();
  await umbracoUi.documentType.doesEntityDetailForbiddenHaveText('Not available in this environment');
});
