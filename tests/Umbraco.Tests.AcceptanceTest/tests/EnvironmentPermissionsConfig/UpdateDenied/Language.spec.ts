import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const languageName = 'Danish (Denmark)';
const languageIsoCode = 'da-DK';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.language.goToLanguages();
});

test('can create and delete languages from the languages collection', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.language.isCollectionActionWithNameVisible('Create');
  await umbracoUi.language.isEntityActionVisibleInCollectionRowForName(languageName, 'Delete');
});

test('can create a language from the languages tree item', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.language.isInlineEntityActionVisibleForName('Languages', 'Create');
});

test('cannot edit a language in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.language.clickLanguageByName(languageName);

  // Assert
  await umbracoUi.language.isReadOnlyTagVisible();
  await umbracoUi.language.isSaveButtonEnabled(false);
  await umbracoUi.language.isWorkspaceNameEditable(false);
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
