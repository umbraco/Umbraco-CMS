import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const languageName = 'Danish (Denmark)';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.language.goToLanguages();
});

test('cannot create a language from the languages collection', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.language.isEntityActionVisibleInCollectionRowForName(languageName, 'Delete');
  await umbracoUi.language.isCollectionActionWithNameVisible('Create', false);
});

test('cannot create a language from the languages tree item', async ({umbracoUi}) => {
  // Arrange
  // The document types root shows its reload action inline only once Create is denied, so the environment permissions have been applied.
  await umbracoUi.language.isInlineEntityActionVisibleForName('Document Types', 'ReloadChildrenOf');

  // Assert
  await umbracoUi.language.isInlineEntityActionVisibleForName('Languages', 'Create', false);
});

test('can edit a language in the workspace', async ({umbracoUi}) => {
  // Act
  await umbracoUi.language.clickLanguageByName(languageName);

  // Assert
  await umbracoUi.language.isSaveButtonEnabled();
  await umbracoUi.language.isReadOnlyTagVisible(false);
  await umbracoUi.language.isWorkspaceNameEditable();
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
