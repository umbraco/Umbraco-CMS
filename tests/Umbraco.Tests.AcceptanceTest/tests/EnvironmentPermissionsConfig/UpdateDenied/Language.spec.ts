import {test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const languageName = 'Danish (Denmark)';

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
