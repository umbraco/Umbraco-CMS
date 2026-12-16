import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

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

test('cannot delete a document type folder from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.documentType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.documentType.clickActionsMenuForDocumentType(documentTypeFolderName);

  // Assert
  await umbracoUi.documentType.isEntityActionWithNameVisible('Rename');
  await umbracoUi.documentType.isEntityActionWithNameVisible('Delete', false);
});

test('cannot delete a document type from its actions menu', async ({umbracoUi}) => {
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

test('cannot delete a document type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const documentType = await umbracoApi.documentType.getByName(documentTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.documentType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.documentTypeFolder}`;
  // The environment permissions are checked before a folder is looked up, so a folder that doesn't exist will do.
  const missingFolderId = crypto.randomUUID();

  // Act
  const deleteResponse = await umbracoApi.delete(`${url}/${documentType.id}`);
  const deleteFolderResponse = await umbracoApi.delete(`${folderUrl}/${missingFolderId}`);

  // Assert
  expect(deleteResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Delete');
  expect(deleteFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteFolderResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Delete');
});

// This needs Create and Update, never Delete. The empty requests are invalid, so they change nothing.
test('can attempt to import a document type or create its template through the Management API', async ({umbracoApi}) => {
  // Arrange
  const documentType = await umbracoApi.documentType.getByName(documentTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.documentType}`;

  // Act
  const importResponse = await umbracoApi.post(`${url}/import`, {});
  const importExistingResponse = await umbracoApi.put(`${url}/${documentType.id}/import`, {});
  const createTemplateResponse = await umbracoApi.post(`${url}/${documentType.id}/template`, {});

  // Assert
  expect(importResponse.status()).not.toBe(ConstantHelper.statusCodes.forbidden);
  expect(importExistingResponse.status()).not.toBe(ConstantHelper.statusCodes.forbidden);
  expect(createTemplateResponse.status()).not.toBe(ConstantHelper.statusCodes.forbidden);
});
