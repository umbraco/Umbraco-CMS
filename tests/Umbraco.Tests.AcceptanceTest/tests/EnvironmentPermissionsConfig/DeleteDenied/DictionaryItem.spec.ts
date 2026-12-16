import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const dictionaryName = 'LockedDictionaryItem';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.dictionary.goToSection(ConstantHelper.sections.dictionary);
});

test('can create a dictionary item from the dictionary collection', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.dictionary.isCollectionActionWithNameVisible('Create');
});

test('cannot delete a dictionary item from its actions menu', async ({umbracoUi}) => {
  // Act
  await umbracoUi.dictionary.clickActionsMenuForDictionary(dictionaryName);

  // Assert
  await umbracoUi.dictionary.isEntityActionWithNameVisible('MoveTo');
  await umbracoUi.dictionary.isEntityActionWithNameVisible('Delete', false);
});

test('can edit a dictionary item in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.dictionary.goToDictionaryItem(dictionaryName);

  // Assert
  await umbracoUi.dictionary.isSaveButtonEnabled();
  await umbracoUi.dictionary.isReadOnlyTagVisible(false);
  await umbracoUi.dictionary.isWorkspaceNameEditable();
  await umbracoUi.dictionary.isTranslationEditableForLanguage('da-DK');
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

// This needs Create and Update, never Delete. The empty requests are invalid, so they change nothing.
test('can attempt to import a dictionary item through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.dictionary}`;

  // Act
  const importResponse = await umbracoApi.post(`${url}/import`, {});

  // Assert
  expect(importResponse.status()).not.toBe(ConstantHelper.statusCodes.forbidden);
});
