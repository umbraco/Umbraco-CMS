import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const languageName = 'Danish (Denmark)';
const languageIsoCode = 'da-DK';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.language.goToLanguages();
});

test('cannot delete a language from the languages collection from its actions menu', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.language.isCollectionActionWithNameVisible('Create');
  await umbracoUi.language.isEntityActionVisibleInCollectionRowForName(languageName, 'Delete', false);
});

test('can edit a language in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.language.clickLanguageByName(languageName);

  // Assert
  await umbracoUi.language.isSaveButtonEnabled();
  await umbracoUi.language.isReadOnlyTagVisible(false);
  await umbracoUi.language.isWorkspaceNameEditable();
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
