import {Page, Locator, expect} from "@playwright/test";
import {UiBaseLocators} from "../UiBaseLocators";
import {ConstantHelper} from "../ConstantHelper";

export class InstallUiHelper extends UiBaseLocators {
  private readonly nameTxt: Locator;
  private readonly emailTxt: Locator;
  private readonly passwordTxt: Locator;
  private readonly databaseTypeInput: Locator;
  private readonly databaseType: Locator;
  private readonly installBtn: Locator;

  constructor(page: Page) {
    super(page);
    this.nameTxt = page.getByLabel('name');
    this.emailTxt = page.getByLabel('email');
    this.passwordTxt = page.getByLabel('password', {exact: true});
    this.databaseTypeInput = page.locator('#database-type').locator('#native');
    this.databaseType = page.locator('#database-type').locator('option:checked');
    this.installBtn = page.getByLabel('Install');
  }

  async goToInstallPage() {
    await this.page.goto(process.env.URL + '/umbraco/install');
  }

  async enterName(name: string) {
    await this.enterText(this.nameTxt, name);
  }

  async enterEmail(email: string) {
    await this.enterText(this.emailTxt, email);
  }

  async enterPassword(password: string) {
    await this.enterText(this.passwordTxt, password);
  }

  async setDatabaseType(databaseType: string) {
    await this.databaseTypeInput.selectOption(databaseType)
  }

  async doesDatabaseHaveType(databaseType: string) {
    await this.hasText(this.databaseType, databaseType);
  }

  async clickInstallButton() {
    await this.click(this.installBtn);
  }

  /**
   * Clicks Install and waits for the install request to finish.
   * Creating and migrating the database can take longer than a page navigation,
   * so the login page that follows cannot be waited for with a navigation timeout alone.
   */
  async clickInstallButtonAndWaitForInstallToComplete() {
    const [installResponse] = await Promise.all([
      this.page.waitForResponse(
        (resp) => resp.url().includes(ConstantHelper.apiEndpoints.installSetup) && resp.request().method() === 'POST',
        {timeout: ConstantHelper.timeout.installation},
      ),
      this.clickInstallButton(),
    ]);
    expect(installResponse.status()).toBe(ConstantHelper.statusCodes.ok);
  }
}
