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

test('cannot create a document type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const documentType = await umbracoApi.documentType.getByName(documentTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.documentType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.documentTypeFolder}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});
  const copyResponse = await umbracoApi.post(`${url}/${documentType.id}/copy`, {target: null});
  const createFolderResponse = await umbracoApi.post(folderUrl, {});
  const importResponse = await umbracoApi.post(`${url}/import`, {});
  const importExistingResponse = await umbracoApi.put(`${url}/${documentType.id}/import`, {});
  const createTemplateResponse = await umbracoApi.post(`${url}/${documentType.id}/template`, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Create');
  expect(copyResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(copyResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Create');
  expect(createFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createFolderResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Create');
  expect(importResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(importResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Create');
  expect(importExistingResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(importExistingResponse.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Create');
  expect(createTemplateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createTemplateResponse.headers()['umb-denied-permission']).toBe('Umb.Template.Create');
});
