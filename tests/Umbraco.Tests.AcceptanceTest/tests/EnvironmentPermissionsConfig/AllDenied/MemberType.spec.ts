import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const memberTypeName = 'LockedMemberType';
const memberTypeFolderName = 'LockedMemberTypeFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.memberType.goToSection(ConstantHelper.sections.settings);
});

test('cannot open the actions menu of the member types root', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberType.isInlineEntityActionVisibleForName('Member Types', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.memberType.isSidebarActionsMenuVisibleForName('Member Types', false);
});

test('cannot open the actions menu of a member type folder', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberType.clickRootFolderCaretButton();
  await umbracoUi.memberType.isInlineEntityActionVisibleForName(memberTypeFolderName, 'ReloadChildrenOf');

  // Assert
  await umbracoUi.memberType.isSidebarActionsMenuVisibleForName(memberTypeFolderName, false);
});

test('can only export a member type from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.memberType.clickActionsMenuForMemberType(memberTypeName);

  // Assert
  await umbracoUi.memberType.isEntityActionWithNameVisible('Export');
  await umbracoUi.memberType.isEntityActionWithNameVisible('Create', false);
  await umbracoUi.memberType.isEntityActionWithNameVisible('DuplicateTo', false);
  await umbracoUi.memberType.isEntityActionWithNameVisible('MoveTo', false);
  await umbracoUi.memberType.isEntityActionWithNameVisible('Delete', false);
});

test('cannot edit a member type in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.memberType.goToMemberType(memberTypeName);

  // Assert
  await umbracoUi.memberType.isReadOnlyTagVisible();
  await umbracoUi.memberType.isSaveButtonEnabled(false);
  await umbracoUi.memberType.isWorkspaceNameEditable(false);
  await umbracoUi.memberType.isPropertyTypeEditable('LockedProperty', false);
  await umbracoUi.memberType.isAddPropertyButtonVisible(false);
});

test('cannot open the create member type workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.memberType.goToWorkspaceRoute('member-type/create/parent/member-type-root/null');

  // Assert
  await umbracoUi.memberType.isEntityDetailForbiddenVisible();
  await umbracoUi.memberType.doesEntityDetailForbiddenHaveText('Not available in this environment');
});

test('cannot create a member type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const memberType = await umbracoApi.memberType.getByName(memberTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberTypeFolder}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});
  const copyResponse = await umbracoApi.post(`${url}/${memberType.id}/copy`, {target: null});
  const createFolderResponse = await umbracoApi.post(folderUrl, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Create');
  expect(copyResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(copyResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Create');
  expect(createFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createFolderResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Create');
});

test('cannot update a member type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const memberType = await umbracoApi.memberType.getByName(memberTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberTypeFolder}`;
  // The environment permissions are checked before a folder is looked up, so a folder that doesn't exist will do.
  const missingFolderId = crypto.randomUUID();

  // Act
  const updateResponse = await umbracoApi.put(`${url}/${memberType.id}`, memberType);
  const moveResponse = await umbracoApi.put(`${url}/${memberType.id}/move`, {target: null});
  const renameFolderResponse = await umbracoApi.put(`${folderUrl}/${missingFolderId}`, {name: 'Renamed'});

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Update');
  expect(moveResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(moveResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Update');
  expect(renameFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(renameFolderResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Update');
});

test('cannot delete a member type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const memberType = await umbracoApi.memberType.getByName(memberTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberType}`;
  const folderUrl = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberTypeFolder}`;
  // The environment permissions are checked before a folder is looked up, so a folder that doesn't exist will do.
  const missingFolderId = crypto.randomUUID();

  // Act
  const deleteResponse = await umbracoApi.delete(`${url}/${memberType.id}`);
  const deleteFolderResponse = await umbracoApi.delete(`${folderUrl}/${missingFolderId}`);

  // Assert
  expect(deleteResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Delete');
  expect(deleteFolderResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteFolderResponse.headers()['umb-denied-permission']).toBe('Umb.MemberType.Delete');
});

// This needs Create and Update, and either may be the one reported when both are denied.
test('cannot import a member type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const memberType = await umbracoApi.memberType.getByName(memberTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberType}`;

  // Act
  const importResponse = await umbracoApi.post(`${url}/import`, {});
  const importExistingResponse = await umbracoApi.put(`${url}/${memberType.id}/import`, {});

  // Assert
  expect(importResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(['Umb.MemberType.Create', 'Umb.MemberType.Update']).toContain(importResponse.headers()['umb-denied-permission']);
  expect(importExistingResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(['Umb.MemberType.Create', 'Umb.MemberType.Update']).toContain(importExistingResponse.headers()['umb-denied-permission']);
});

// Listing the available compositions only reads, even though it is a POST.
test('can list the available compositions of a member type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberType}`;
  const noCompositions = {id: null, currentPropertyAliases: [], currentCompositeIds: []};

  // Act
  const response = await umbracoApi.post(`${url}/available-compositions`, noCompositions);

  // Assert
  expect(response.status()).toBe(ConstantHelper.statusCodes.ok);
});
