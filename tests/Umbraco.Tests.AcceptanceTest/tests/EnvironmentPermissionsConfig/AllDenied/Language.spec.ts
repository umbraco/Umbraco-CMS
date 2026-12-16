import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const languageName = 'Danish (Denmark)';
const languageIsoCode = 'da-DK';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.language.goToLanguages();
});

test('cannot create or delete a language from the languages collection', async ({umbracoUi}) => {
  // Arrange
  await umbracoUi.language.isLanguageNameVisible(languageName);
  // The document types root shows its reload action inline only once Create is denied, so the environment permissions have been applied.
  await umbracoUi.language.isInlineEntityActionVisibleForName('Document Types', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.language.isCollectionActionWithNameVisible('Create', false);
  await umbracoUi.language.isEntityActionVisibleInCollectionRowForName(languageName, 'Delete', false);
});

test('cannot create a language from the languages tree item', async ({umbracoUi}) => {
  // Arrange
  // The document types root shows its reload action inline only once Create is denied, so the environment permissions have been applied.
  await umbracoUi.language.isInlineEntityActionVisibleForName('Document Types', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.language.isInlineEntityActionVisibleForName('Languages', 'Create', false);
});

test('cannot edit a language in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.language.clickLanguageByName(languageName);

  // Assert
  await umbracoUi.language.isReadOnlyTagVisible();
  await umbracoUi.language.isSaveButtonEnabled(false);
  await umbracoUi.language.isWorkspaceNameEditable(false);
});

test('cannot open the create language workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.language.goToWorkspaceRoute('language/create');

  // Assert
  await umbracoUi.language.isEntityDetailForbiddenVisible();
  await umbracoUi.language.doesEntityDetailForbiddenHaveText('Not available in this environment');
});

test('cannot create a language through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.language}`;

  // Act
  const createResponse = await umbracoApi.post(url, {});

  // Assert
  expect(createResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(createResponse.headers()['umb-denied-permission']).toBe('Umb.Language.Create');
});

test('cannot update a language through the Management API', async ({umbracoApi}) => {
  // Arrange
  const language = await umbracoApi.language.get(languageIsoCode);
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.language}`;

  // Act
  const updateResponse = await umbracoApi.put(`${url}/${languageIsoCode}`, language);

  // Assert
  expect(updateResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(updateResponse.headers()['umb-denied-permission']).toBe('Umb.Language.Update');
});

test('cannot delete a language through the Management API', async ({umbracoApi}) => {
  // Arrange
  const url = `${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.language}`;

  // Act
  const deleteResponse = await umbracoApi.delete(`${url}/${languageIsoCode}`);

  // Assert
  expect(deleteResponse.status()).toBe(ConstantHelper.statusCodes.forbidden);
  expect(deleteResponse.headers()['umb-denied-permission']).toBe('Umb.Language.Delete');
});
