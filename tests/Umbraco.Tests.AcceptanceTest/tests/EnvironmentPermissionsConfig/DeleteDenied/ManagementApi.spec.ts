import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

const endpoints = ConstantHelper.apiEndpoints;
const permissions = ConstantHelper.environmentPermissions;
// The environment permissions are checked before the item is looked up, so deleting an item that doesn't exist is
// refused all the same, while a delete that is not refused leaves the seeded items in place.
const missingId = crypto.randomUUID();

const items = [
  {name: 'data type', endpoint: endpoints.dataType, permissions: permissions.dataType, missingPath: missingId},
  {name: 'dictionary item', endpoint: endpoints.dictionary, permissions: permissions.dictionaryItem, missingPath: missingId},
  {name: 'document type', endpoint: endpoints.documentType, permissions: permissions.documentType, missingPath: missingId},
  {name: 'language', endpoint: endpoints.language, permissions: permissions.language, missingPath: 'xx-XX'},
  {name: 'media type', endpoint: endpoints.mediaType, permissions: permissions.mediaType, missingPath: missingId},
  {name: 'member group', endpoint: endpoints.memberGroup, permissions: permissions.memberGroup, missingPath: missingId},
  {name: 'member type', endpoint: endpoints.memberType, permissions: permissions.memberType, missingPath: missingId},
  {name: 'partial view', endpoint: endpoints.partialView, permissions: permissions.partialView, missingPath: encodeURIComponent('Missing.cshtml')},
  {name: 'script', endpoint: endpoints.script, permissions: permissions.script, missingPath: encodeURIComponent('Missing.js')},
  {name: 'stylesheet', endpoint: endpoints.stylesheet, permissions: permissions.stylesheet, missingPath: encodeURIComponent('Missing.css')},
  {name: 'template', endpoint: endpoints.template, permissions: permissions.template, missingPath: missingId},
  {name: 'webhook', endpoint: endpoints.webhook, permissions: permissions.webhook, missingPath: missingId},
];
const folders = [
  {name: 'data type', endpoint: endpoints.dataTypeFolder, permissions: permissions.dataType, missingPath: missingId},
  {name: 'document type', endpoint: endpoints.documentTypeFolder, permissions: permissions.documentType, missingPath: missingId},
  {name: 'media type', endpoint: endpoints.mediaTypeFolder, permissions: permissions.mediaType, missingPath: missingId},
  {name: 'member type', endpoint: endpoints.memberTypeFolder, permissions: permissions.memberType, missingPath: missingId},
  {name: 'partial view', endpoint: endpoints.partialViewFolder, permissions: permissions.partialView, missingPath: 'MissingFolder'},
  {name: 'script', endpoint: endpoints.scriptFolder, permissions: permissions.script, missingPath: 'MissingFolder'},
  {name: 'stylesheet', endpoint: endpoints.stylesheetFolder, permissions: permissions.stylesheet, missingPath: 'MissingFolder'},
];

for (const item of items) {
  test(`cannot delete a ${item.name} through the Management API`, async ({umbracoApi}) => {
    // Act
    const response = await umbracoApi.delete(`${umbracoApi.baseUrl}${item.endpoint}/${item.missingPath}`);

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBe(item.permissions.delete);
  });
}

for (const folder of folders) {
  test(`cannot delete a ${folder.name} folder through the Management API`, async ({umbracoApi}) => {
    // Act
    const response = await umbracoApi.delete(`${umbracoApi.baseUrl}${folder.endpoint}/${folder.missingPath}`);

    // Assert
    expect(umbracoApi.getDeniedPermission(response)).toBe(folder.permissions.delete);
  });
}
