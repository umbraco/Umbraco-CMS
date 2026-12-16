import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const memberTypeName = 'LockedMemberType';
const memberTypeFolderName = 'LockedMemberTypeFolder';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.memberType.goToSection(ConstantHelper.sections.settings);
});

test('can create a member type from the member types root', async ({umbracoUi}) => {
  // Act
  await umbracoUi.memberType.clickActionsMenuAtRoot();

  // Assert
  await umbracoUi.memberType.isEntityActionWithNameVisible('Create');
});

test('cannot delete a member type folder from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.memberType.clickActionsMenuForMemberType(memberTypeFolderName);

  // Assert
  await umbracoUi.memberType.isEntityActionWithNameVisible('Folder.Update');
  await umbracoUi.memberType.isEntityActionWithNameVisible('Delete', false);
});

test('cannot delete a member type from its actions menu', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.memberType.clickRootFolderCaretButton();

  // Act
  await umbracoUi.memberType.clickActionsMenuForMemberType(memberTypeName);

  // Assert
  await umbracoUi.memberType.isEntityActionWithNameVisible('MoveTo');
  await umbracoUi.memberType.isEntityActionWithNameVisible('Delete', false);
});

test('can edit a member type in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.memberType.goToMemberType(memberTypeName);

  // Assert
  await umbracoUi.memberType.isSaveButtonEnabled();
  await umbracoUi.memberType.isReadOnlyTagVisible(false);
  await umbracoUi.memberType.isWorkspaceNameEditable();
  await umbracoUi.memberType.isPropertyTypeEditable('LockedProperty');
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

// This needs Create and Update, never Delete. The empty requests are invalid, so they change nothing.
test('can attempt to import a member type through the Management API', async ({umbracoApi}) => {
  // Arrange
  const memberType = await umbracoApi.memberType.getByName(memberTypeName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.memberType}`;

  // Act
  const importResponse = await umbracoApi.post(`${url}/import`, {});
  const importExistingResponse = await umbracoApi.put(`${url}/${memberType.id}/import`, {});

  // Assert
  expect(importResponse.status()).not.toBe(ConstantHelper.statusCodes.forbidden);
  expect(importExistingResponse.status()).not.toBe(ConstantHelper.statusCodes.forbidden);
});
