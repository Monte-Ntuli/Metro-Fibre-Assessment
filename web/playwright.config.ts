import { defineConfig, devices } from '@playwright/test';

const ci = !!process.env['CI'];

/**
 * End-to-end tests: a real browser against the real Angular app and the real API, with nothing
 * faked. Playwright starts both, or reuses them if they are already running locally.
 */
export default defineConfig({
  testDir: 'e2e',
  fullyParallel: true,
  forbidOnly: ci,
  retries: ci ? 1 : 0,
  workers: ci ? 1 : undefined,
  reporter: ci ? [['list'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: 'http://localhost:4200',
    trace: 'retain-on-failure',
  },
  projects: [
    {
      name: 'chromium',
      // Locally this uses the Chrome already installed. CI installs Playwright's Chromium.
      use: { ...devices['Desktop Chrome'], channel: ci ? undefined : 'chrome' },
    },
  ],
  webServer: [
    {
      name: 'api',
      command: 'dotnet run --project ../src/RecipeOptimiser.Api --launch-profile http',
      url: 'http://localhost:5183/api/v1/recipes',
      reuseExistingServer: !ci,
      timeout: 120_000,
    },
    {
      name: 'web',
      command: 'npm start',
      url: 'http://localhost:4200',
      reuseExistingServer: !ci,
      timeout: 120_000,
    },
  ],
});
