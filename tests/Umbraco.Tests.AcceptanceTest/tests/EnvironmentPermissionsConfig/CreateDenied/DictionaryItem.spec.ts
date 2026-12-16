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
  await umbracoUi.dictionary.isDictionaryRootEntityActionVisible('ReloadChildrenOf');
  await umbracoUi.dictionary.doesDictionaryCollectionContainText(dictionaryName);

  // Assert
  await umbracoUi.dictionary.isCollectionActionWithNameVisible('Create', false);
});

test('cannot create or import a dictionary item under a dictionary item', async ({umbracoUi}) => {
  // Act
  await umbracoUi.dictionary.clickActionsMenuForDictionary(dictionaryName);

  // Assert
  await umbracoUi.dictionary.isEntityActionWithNameVisible('Delete');
  await umbracoUi.dictionary.isEntityActionWithNameVisible('Create', false);
  await umbracoUi.dictionary.isEntityActionWithNameVisible('Import', false);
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
  const importResponse = await umbracoApi.post(`${url}/import`, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.DictionaryItem.Create');
  expect(importResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(importResponse.headers()['umb-denied-permission']).toBe('Umb.DictionaryItem.Create');
});
