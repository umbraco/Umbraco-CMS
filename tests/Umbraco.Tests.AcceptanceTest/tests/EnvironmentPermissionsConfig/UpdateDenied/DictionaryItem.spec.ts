import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const dictionaryName = 'LockedDictionaryItem';

test.beforeEach(async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.dictionary.goToSection(ConstantHelper.sections.dictionary);
});

test('can open the actions menu of the dictionary root', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.dictionary.isDictionaryRootActionsMenuVisible();
});

test('can create a dictionary item from the dictionary collection', async ({umbracoUi}) => {
  // Assert
  await umbracoUi.dictionary.isCollectionActionWithNameVisible('Create');
});

test('cannot import into or move a dictionary item', async ({umbracoUi}) => {
  // Act
  await umbracoUi.dictionary.clickActionsMenuForDictionary(dictionaryName);

  // Assert
  await umbracoUi.dictionary.isEntityActionWithNameVisible('Delete');
  await umbracoUi.dictionary.isEntityActionWithNameVisible('Import', false);
  await umbracoUi.dictionary.isEntityActionWithNameVisible('MoveTo', false);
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
