import { expect, type Locator, type Page } from '@playwright/test';

/**
 * Moves between screens with the app's own links. A full page load would discard the saved
 * pantry, which lives in the browser.
 */
export async function openScreen(page: Page, name: string): Promise<void> {
  await page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name }).click();
  await expect(page.getByRole('heading', { level: 2, name })).toBeVisible();
}

/** Presses Solve and returns the result once it is on screen. */
export async function solve(page: Page): Promise<Locator> {
  await page.getByRole('button', { name: 'Solve', exact: true }).click();
  const result = page.getByRole('region', { name: 'Result', exact: true });
  await expect(result).toBeVisible();
  return result;
}
