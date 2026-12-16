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

test('cannot rename a document type folder from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.documentType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.documentType.clickActionsMenuForDocumentType(documentTypeFolderName);

  // Assert
  await umbracoUi.documentType.isEntityActionWithNameVisible('Delete');
  await umbracoUi.documentType.isEntityActionWithNameVisible('Rename', false);
});

test('cannot move a document type from its actions menu', async ({umbracoUi}) => {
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
  const importResponse = await umbracoApi.post(`${url}/import`, {});
  const importExistingResponse = await umbracoApi.put(`${url}/${documentType.id}/import`, {});
  const createTemplateResponse = await umbracoApi.post(`${url}/${documentType.id}/template`, {});

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Update');
  expect(moveResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(moveResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Update');
  expect(renameFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(renameFolderResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Update');
  expect(importResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(importResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Update');
  expect(importExistingResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(importExistingResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Update');
  expect(createTemplateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createTemplateResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Update');
});
