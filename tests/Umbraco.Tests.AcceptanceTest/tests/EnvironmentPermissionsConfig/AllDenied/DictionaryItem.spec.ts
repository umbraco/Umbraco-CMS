import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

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
