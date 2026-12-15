import {ConstantHelper, test} from '@umbraco/acceptance-test-helpers';
import {expect} from '@playwright/test';

const adminEmail = process.env.UMBRACO_USER_LOGIN;
const adminPassword = process.env.UMBRACO_USER_PASSWORD;

test.beforeEach(async ({umbracoApi, umbracoUi}) => {
  await umbracoApi.resetAuthState();
  await umbracoUi.goToBackOffice();
  await umbracoUi.login.isLoginPageVisible();
});

test.afterEach(async ({umbracoApi}) => {
  await umbracoApi.loginToAdminUser();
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

test('Back after redirect login can revisit the consumed callback without losing the session', {tag: '@smoke'}, async ({umbracoUi}) => {
  await umbracoUi.login.loginWithCredentials(adminEmail, adminPassword);
  await umbracoUi.login.isBackOfficeMainVisible(true);

  await umbracoUi.page.goBack();
  await umbracoUi.login.isBackOfficeMainVisible(true);
});

test('a stale peer cannot redirect an unmatched callback into another login popup', {tag: '@smoke'}, async ({umbracoUi}) => {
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
  test(`can resume a timed-out session with a ${detached ? 'detached' : 'connected'} popup`, {tag: '@smoke'}, async ({umbracoUi}) => {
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
