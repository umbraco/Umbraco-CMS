import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

// Seeded by AdditionalSetup/EnvironmentPermissionsComposer.cs
const documentTypeName = 'LockedDocumentType';
const documentTypeFolderName = 'LockedDocumentTypeFolder';

test('blocks creating a document type in the backoffice', async ({umbracoUi}) => {
  await umbracoUi.goToBackOffice();
  await umbracoUi.documentType.goToSection(ConstantHelper.sections.settings);
  const settingsSectionUrl = umbracoUi.page.url();

  await test.step('Tree', async () => {
    await umbracoUi.documentType.isInlineEntityActionVisibleForName('Document Types', 'ReloadChildrenOf');
    await umbracoUi.documentType.isSidebarActionsMenuVisibleForName('Document Types', false);
    await umbracoUi.documentType.clickRootFolderCaretButton();
    await umbracoUi.documentType.clickActionsMenuForDocumentType(documentTypeFolderName);
    await umbracoUi.documentType.isEntityActionWithNameVisible('Delete');
    await umbracoUi.documentType.isEntityActionWithNameVisible('Create', false);
    await umbracoUi.page.keyboard.press('Escape');
    await umbracoUi.documentType.clickActionsMenuForDocumentType(documentTypeName);
    await umbracoUi.documentType.isEntityActionWithNameVisible('Delete');
    await umbracoUi.documentType.isEntityActionWithNameVisible('Create', false);
    await umbracoUi.documentType.isEntityActionWithNameVisible('DuplicateTo', false);
    await umbracoUi.page.keyboard.press('Escape');
  });

  await test.step('Workspace', async () => {
    await umbracoUi.documentType.goToDocumentType(documentTypeName);
    await umbracoUi.documentType.isSaveButtonEnabled();
    await umbracoUi.documentType.isReadOnlyTagVisible(false);
    await umbracoUi.documentType.isWorkspaceNameEditable();
    await umbracoUi.documentType.isPropertyTypeEditable('LockedProperty');
  });

  await test.step('Create route', async () => {
    await umbracoUi.page.goto(`${settingsSectionUrl}/workspace/document-type/create/parent/document-type-root/null/null`);
    await umbracoUi.documentType.isEntityDetailForbiddenVisible();
    await umbracoUi.documentType.doesEntityDetailForbiddenHaveText('Not available in this environment');
  });
});

test('blocks creating a document type through the Management API', async ({umbracoApi}) => {
  // Act
  const response = await umbracoApi.post(`${umbracoApi.baseUrl}${ConstantHelper.apiEndpoints.documentType}`, {});

  // Assert
  expect(response.status()).toBe(403);
  expect(response.headers()['umb-denied-permission']).toBe('Umb.DocumentType.Create');
});
