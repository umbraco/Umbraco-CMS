import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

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

test('cannot create a document type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const documentType = await umbracoApi.documentType.getByName(documentTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.documentType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.documentTypeFolder}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});
  const copyResponse = await umbracoApi.post(`${url}/${documentType.id}/copy`, {target: null});
  const createFolderResponse = await umbracoApi.post(folderUrl, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Create');
  expect(copyResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(copyResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Create');
  expect(createFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createFolderResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Create');
});

test('cannot update a document type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const documentType = await umbracoApi.documentType.getByName(documentTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.documentType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.documentTypeFolder}`;
  // The environment permissions are checked before a folder is looked up, so a folder that doesn't exist will do.
  const missingFolderId = crypto.randomUUID();

  // Act
  const updateResponse = await umbracoApi.put(`${url}/${documentType.id}`, documentType);
  const moveResponse = await umbracoApi.put(`${url}/${documentType.id}/move`, {target: null});
  const renameFolderResponse = await umbracoApi.put(`${folderUrl}/${missingFolderId}`, {name: 'Renamed'});

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Update');
  expect(moveResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(moveResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Update');
  expect(renameFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(renameFolderResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Update');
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

// This needs Create and Update, and either may be the one reported when both are denied.
test('cannot import a document type or create its template through the Management API', async ({umbracoApi}) => {
  // Arrange
  const documentType = await umbracoApi.documentType.getByName(documentTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.documentType}`;

  // Act
  const importResponse = await umbracoApi.post(`${url}/import`, {});
  const importExistingResponse = await umbracoApi.put(`${url}/${documentType.id}/import`, {});
  const createTemplateResponse = await umbracoApi.post(`${url}/${documentType.id}/template`, {});

  // Assert
  expect(importResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(['Umb.DocumentType.Create', 'Umb.DocumentType.Update']).toContain(importResponse.headers()['umb-denied-permission']);
  expect(importExistingResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(['Umb.DocumentType.Create', 'Umb.DocumentType.Update']).toContain(importExistingResponse.headers()['umb-denied-permission']);
  expect(createTemplateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(['Umb.Template.Create', 'Umb.DocumentType.Update']).toContain(createTemplateResponse.headers()['umb-denied-permission']);
});

// Listing the available compositions only reads, even though it is a POST.
test('can list the available compositions of a document type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.documentType}`;
  const noCompositions = {id: null, currentPropertyAliases: [], currentCompositeIds: []};

  // Act
  const response = await umbracoApi.post(`${url}/available-compositions`, noCompositions);

  // Assert
  expect(response.status()).toBe(ConstantHelper.statusCodes.ok);
});
