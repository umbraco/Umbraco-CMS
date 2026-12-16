import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const dictionaryName = 'LockedDictionaryItem';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.dictionary.goToSection(ConstantHelper.sections.dictionary);
});

test('cannot open the actions menu of the dictionary root', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.dictionary.isDictionaryRootEntityActionVisible('ReloadChildrenOf');

  // Assert
  await umbracoUi.dictionary.isDictionaryRootActionsMenuVisible(false);
});

test('cannot create a dictionary item from the dictionary collection', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.dictionary.doesDictionaryCollectionContainText(dictionaryName);

  // Assert
  await umbracoUi.dictionary.isCollectionActionWithNameVisible('Create', false);
});

test('can only export a dictionary item from its actions menu', async ({umbracoUi}) => {
  // Act
  await umbracoUi.dictionary.clickActionsMenuForDictionary(dictionaryName);

  // Assert
  await umbracoUi.dictionary.isEntityActionWithNameVisible('Export');
  await umbracoUi.dictionary.isEntityActionWithNameVisible('Create', false);
  await umbracoUi.dictionary.isEntityActionWithNameVisible('Import', false);
  await umbracoUi.dictionary.isEntityActionWithNameVisible('MoveTo', false);
  await umbracoUi.dictionary.isEntityActionWithNameVisible('Delete', false);
});

test('cannot edit a dictionary item in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.dictionary.goToDictionaryItem(dictionaryName);

  // Assert
  await umbracoUi.dictionary.isReadOnlyTagVisible();
  await umbracoUi.dictionary.isSaveButtonEnabled(false);
  await umbracoUi.dictionary.isWorkspaceNameEditable(false);
  await umbracoUi.dictionary.isTranslationEditableForLanguage('da-DK', false);
});

test('cannot open the create dictionary item workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.dictionary.goToWorkspaceRoute('dictionary/create/parent/dictionary-root/null');

  // Assert
  await umbracoUi.dictionary.isEntityDetailForbiddenVisible();
  await umbracoUi.dictionary.doesEntityDetailForbiddenHaveText('Not available in this environment');
});

test('cannot create a dictionary item through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.dictionary}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.DictionaryItem.Create');
});

test('cannot update a dictionary item through the Management API', async ({umbracoApi}) => {
  // Arrange
  const dictionaryItem = await umbracoApi.dictionary.getByName(dictionaryName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.dictionary}`;

  // Act
  const updateResponse = await umbracoApi.put(`${url}/${dictionaryItem.id}`, dictionaryItem);
  const moveResponse = await umbracoApi.put(`${url}/${dictionaryItem.id}/move`, {target: null});

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.DictionaryItem.Update');
  expect(moveResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(moveResponse.headers()['umb-denied-permission']).toBe('Umb.DictionaryItem.Update');
});

test('cannot delete a dictionary item through the Management API', async ({umbracoApi}) => {
  // Arrange
  const dictionaryItem = await umbracoApi.dictionary.getByName(dictionaryName);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.dictionary}`;

  // Act
  const deleteResponse = await umbracoApi.delete(`${url}/${dictionaryItem.id}`);

  // Assert
  expect(deleteResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteResponse.headers()['umb-denied-permission']).toBe('Umb.DictionaryItem.Delete');
});

// This needs Create and Update, and either may be the one reported when both are denied.
test('cannot import a dictionary item through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.dictionary}`;

  // Act
  const importResponse = await umbracoApi.post(`${url}/import`, {});

  // Assert
  expect(importResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(['Umb.DictionaryItem.Create', 'Umb.DictionaryItem.Update']).toContain(importResponse.headers()['umb-denied-permission']);
});
