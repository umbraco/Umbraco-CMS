import {defineConfig, devices} from '@playwright/test';
import * as path from "path";

require('dotenv').config();

export const STORAGE_STATE = path.join(__dirname, 'playwright/.auth/user.json');

export default defineConfig({
  testDir: './tests/',
  /* Maximum time one test can run for. */
  timeout: 60 * 1000,
  expect: {
    /**
     * Maximum time expect() should wait for the condition to be met.
     * For example in `await expect(locator).toHaveText();`
     */
    timeout: 5000
  },
  /* Fail the build on CI if you accidentally left test.only in the source code. */
  forbidOnly: !!process.env.CI,
  /* Retry on CI only */
  retries: 2,
  // We don't want to run parallel, as tests might differ in state
  workers: 1,
  /* Reporter to use. See https://playwright.dev/docs/test-reporters */
  //reporter: process.env.CI ? 'line' : 'html',
  reporter: process.env.CI ? [['line'], ['junit', {outputFile: 'results/results.xml'}]] : 'html',
  outputDir: "./results",
  /* Shared settings for all the projects below. See https://playwright.dev/docs/api/class-testoptions. */
  use: {
    /* Maximum time each action such as `click()` can take. Defaults to 0 (no limit). */
    actionTimeout: 0,
    // When working locally it can be a good idea to use trace: 'on-first-retry' instead of 'retain-on-failure', it can cut the local test times in half.
    trace: 'retain-on-failure',
    ignoreHTTPSErrors: true,
    testIdAttribute: 'data-mark'
  },

  /* Configure projects for major browsers */
  projects: [
    // Setup project
    {
      name: 'setup',
      testMatch: '**/*.setup.ts',
    },
    {
      name: 'defaultConfig',
      testMatch: 'DefaultConfig/**',
      dependencies: ['setup'],
      use: {
        ...devices['Desktop Chrome'],
        // Use prepared auth state.
        ignoreHTTPSErrors: true,
        storageState: STORAGE_STATE
      }
    },
    {
      name: 'extensionRegistry',
      testMatch: 'ExtensionRegistry/**/*.spec.ts',
      dependencies: ['setup'],
      use: {
        ...devices['Desktop Chrome'],
        // Use prepared auth state.
        ignoreHTTPSErrors: true,
        storageState: STORAGE_STATE
      }
    },
    {
      name: 'segments',
      testMatch: 'Segments/**/*.spec.ts',
      dependencies: ['setup'],
      use: {
        ...devices['Desktop Chrome'],
        // Use prepared auth state.
        ignoreHTTPSErrors: true,
        storageState: STORAGE_STATE
      }
    },
    {
      name: 'entityDataPicker',
      testMatch: 'EntityDataPicker/**/*.spec.ts',
      dependencies: ['setup'],
      use: {
        ...devices['Desktop Chrome'],
        // Use prepared auth state.
        ignoreHTTPSErrors: true,
        storageState: STORAGE_STATE
      }
    },
    {
      name: 'deliveryApi',
      testMatch: 'DeliveryApi/**',
      dependencies: ['setup'],
      use: {
        ...devices['Desktop Chrome'],
        // Use prepared auth state.
        ignoreHTTPSErrors: true,
        storageState: STORAGE_STATE
      }
    },
    {
      name: 'externalLoginAzureADB2C',
      testMatch: 'ExternalLogin/AzureADB2C/**',
      use: {
        ...devices['Desktop Chrome'],
        ignoreHTTPSErrors: true,
      }
    },
    // Unauthenticated: this exercises the login screen itself (a late-registered auth provider).
    {
      name: 'authProviderLateRegistration',
      testMatch: 'AuthProviderLateRegistration/**/*.spec.ts',
      use: {
        ...devices['Desktop Chrome'],
        ignoreHTTPSErrors: true,
      }
    },
    // This project is used to test the install steps, for that we do not need to authenticate.
    {
      name: 'unattendedInstallConfig',
      testMatch: 'UnattendedInstallConfig/**',
      use: {
        ...devices['Desktop Chrome']
      }
    },
    {
      name: 'allowEditInvariantConfig',
      testMatch: 'AllowEditInvariantConfig/**',
      dependencies: ['setup'],
      use: {
        ...devices['Desktop Chrome'],
        // Use prepared auth state.
        ignoreHTTPSErrors: true,
        storageState: STORAGE_STATE
      }
    },
    {
      name: 'contentSettingConfig',
      testMatch: 'ContentSettingConfig/**',
      dependencies: ['setup'],
      use: {
        ...devices['Desktop Chrome'],
        // Use prepared auth state.
        ignoreHTTPSErrors: true,
        storageState: STORAGE_STATE
      }
    },
    {
      name: 'smtp',
      testMatch: 'SMTP/*.spec.ts',
      dependencies: ['setup'],
      use: {
        ...devices['Desktop Chrome'],
        // Use prepared auth state.
        ignoreHTTPSErrors: true,
        storageState: STORAGE_STATE
      }
    },
    {
      name: 'imagingSettingConfig',
      testMatch: 'ImagingSettingConfig/*.spec.ts',
      dependencies: ['setup'],
      use: {
        ...devices['Desktop Chrome'],
        // Use prepared auth state.
        ignoreHTTPSErrors: true,
        storageState: STORAGE_STATE
      }
    },
    {
      name: 'environmentPermissionsCreateDenied',
      testMatch: 'EnvironmentPermissionsConfig/CreateDenied/*.spec.ts',
      dependencies: ['setup'],
      use: {
        ...devices['Desktop Chrome'],
        // Use prepared auth state.
        ignoreHTTPSErrors: true,
        storageState: STORAGE_STATE
      }
    },
    {
      name: 'environmentPermissionsUpdateDenied',
      testMatch: 'EnvironmentPermissionsConfig/UpdateDenied/*.spec.ts',
      dependencies: ['setup'],
      use: {
        ...devices['Desktop Chrome'],
        // Use prepared auth state.
        ignoreHTTPSErrors: true,
        storageState: STORAGE_STATE
      }
    },
    {
      name: 'environmentPermissionsDeleteDenied',
      testMatch: 'EnvironmentPermissionsConfig/DeleteDenied/*.spec.ts',
      dependencies: ['setup'],
      use: {
        ...devices['Desktop Chrome'],
        // Use prepared auth state.
        ignoreHTTPSErrors: true,
        storageState: STORAGE_STATE
      }
    },
    {
      name: 'environmentPermissionsAllDenied',
      testMatch: 'EnvironmentPermissionsConfig/AllDenied/*.spec.ts',
      dependencies: ['setup'],
      use: {
        ...devices['Desktop Chrome'],
        // Use prepared auth state.
        ignoreHTTPSErrors: true,
        storageState: STORAGE_STATE
      }
    }
  ],
});
