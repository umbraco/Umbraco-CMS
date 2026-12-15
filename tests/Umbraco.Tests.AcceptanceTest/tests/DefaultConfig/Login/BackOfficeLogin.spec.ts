import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

const testUserName = 'Test Login User';
const testUserEmail = 'testloginuser@acceptance.test';
const testUserPassword = 'TestLoginUser123!';
const userGroupName = 'Writers';
const wrongPassword = 'WrongPassword123!';
const unknownEmail = 'does-not-exist@acceptance.test';

const adminEmail = process.env.UMBRACO_USER_LOGIN;
const adminPassword = process.env.UMBRACO_USER_PASSWORD;

test.beforeEach(async ({umbracoApi, umbracoUi}) => {
  await umbracoApi.user.ensureNameNotExists(testUserName);
  await umbracoApi.resetAuthState();
  await umbracoUi.goToBackOffice();
  await umbracoUi.login.isLoginPageVisible();
});

test.afterEach(async ({umbracoApi}) => {
  await umbracoApi.loginToAdminUser();
  await umbracoApi.user.ensureNameNotExists(testUserName);
});

test('can log in with valid credentials', {tag: '@smoke'}, async ({umbracoUi}) => {
  // Act
  await umbracoUi.login.loginWithCredentials(adminEmail, adminPassword);

  // Assert
  await umbracoUi.login.isBackOfficeMainVisible(true);
});

// A different site on this origin can still advertise a live session after the server changes.
function advertiseStaleSession() {
  const channel = new BroadcastChannel('umb:auth');
  channel.onmessage = ({data}) => {
    if (data.type !== 'sessionRequest') return;
    const expiresAt = Math.floor(Date.now() / 1000) + 600;
    channel.postMessage({type: 'sessionResponse', session: {accessTokenExpiresAt: expiresAt, expiresAt}});
  };
}

test('a stale peer cannot redirect an unmatched callback into another login popup', async ({umbracoUi}) => {
  await umbracoUi.page.evaluate(advertiseStaleSession);
  const context = umbracoUi.page.context();
  const tab = await context.newPage();
  try {
    await tab.goto(new URL('/umbraco/oauth_complete?code=unused&state=unmatched', umbracoUi.page.url()).href);
    await expect(tab.locator('umb-app-oauth umb-app-error')).toBeVisible();
  } finally {
    await tab.close();
  }
});

for (const detached of [false, true]) {
  test(`can resume a timed-out session with a ${detached ? 'detached' : 'connected'} popup`, async ({umbracoUi}) => {
    await umbracoUi.page.evaluate(advertiseStaleSession);
    const context = umbracoUi.page.context();
    const tab = await context.newPage();
    try {
      await tab.goto(new URL('/umbraco', umbracoUi.page.url()).href);
      const [popup] = await Promise.all([
        tab.waitForEvent('popup'),
        tab.getByRole('button', {name: 'Sign in with Umbraco'}).click()
      ]);
      await popup.waitForURL(/\/umbraco\/login\?/);
      if (detached) {
        // Simulate a cross-origin provider which severs the opener before returning to login.
        const loginUrl = popup.url();
        await popup.route('https://provider.invalid/', route => route.fulfill({
          contentType: 'text/html',
          headers: {'Cross-Origin-Opener-Policy': 'same-origin'},
          body: '<title>External login</title>'
        }));
        await popup.goto('https://provider.invalid/');
        expect(await popup.evaluate(() => window.opener === null)).toBe(true);
        await popup.goto(loginUrl);
      }

      expect(await popup.evaluate(() => window.opener === null)).toBe(detached);
      await popup.locator('[name="username"]').fill(adminEmail);
      await popup.locator('[name="password"]').fill(adminPassword);
      await popup.getByLabel('Login').click();
      await expect(tab.locator('umb-backoffice-main')).toBeVisible({timeout: ConstantHelper.timeout.navigation});
      await expect.poll(() => popup.isClosed()).toBe(true);
      expect(umbracoUi.page.isClosed()).toBe(false);
    } finally {
      await tab.close();
    }
  });
}

test('cannot log in with invalid password', async ({umbracoUi}) => {
  // Act
  await umbracoUi.login.loginWithCredentials(adminEmail, wrongPassword);

  // Assert
  await umbracoUi.login.isLoginPageVisible();
  await umbracoUi.login.doesLoginErrorMessageHaveText(ConstantHelper.loginErrorMessages.invalidCredentials);
});

test('cannot log in with unknown email', async ({umbracoUi}) => {
  // Act
  await umbracoUi.login.loginWithCredentials(unknownEmail, adminPassword);

  // Assert
  await umbracoUi.login.isLoginPageVisible();
  await umbracoUi.login.doesLoginErrorMessageHaveText(ConstantHelper.loginErrorMessages.invalidCredentials);
});

test('cannot login with with empty account details', async ({umbracoUi}) => {
  // Act
  await umbracoUi.login.clickLoginButton();

  // Assert
  await umbracoUi.login.isLoginPageVisible();
  await umbracoUi.login.doesUsernameInputErrorHaveText(ConstantHelper.loginErrorMessages.emptyEmail);
  await umbracoUi.login.doesPasswordInputErrorHaveText(ConstantHelper.loginErrorMessages.emptyPassword);
});

test('cannot log in with disabled account', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  await umbracoApi.loginToAdminUser();
  const userGroup = await umbracoApi.userGroup.getByName(userGroupName);
  const userId = await umbracoApi.user.createDefaultUser(testUserName, testUserEmail, [userGroup.id]);
  await umbracoApi.user.updatePassword(userId, testUserPassword);
  await umbracoApi.user.disable([userId]);
  await umbracoApi.resetAuthState();
  await umbracoUi.goToBackOffice();

  // Act
  await umbracoUi.login.loginWithCredentials(testUserEmail, testUserPassword);

  // Assert
  await umbracoUi.login.isLoginPageVisible();
  await umbracoUi.login.doesLoginErrorMessageHaveText(ConstantHelper.loginErrorMessages.lockedAccount);
});

test('cannot log in with locked-out account', async ({umbracoApi, umbracoUi}) => {
  // Arrange
  await umbracoApi.loginToAdminUser();
  const userGroup = await umbracoApi.userGroup.getByName(userGroupName);
  const userId = await umbracoApi.user.createDefaultUser(testUserName, testUserEmail, [userGroup.id]);
  await umbracoApi.user.updatePassword(userId, testUserPassword);
  await umbracoApi.user.lockOutByFailedLogins(testUserEmail);
  await umbracoApi.resetAuthState();
  await umbracoUi.goToBackOffice();

  // Act
  await umbracoUi.login.loginWithCredentials(testUserEmail, testUserPassword);

  // Assert
  await umbracoUi.login.isLoginPageVisible();
  await umbracoUi.login.doesLoginErrorMessageHaveText(ConstantHelper.loginErrorMessages.lockedAccount);
});
