import { expect, test } from '@playwright/test';
import { openScreen, solve } from './helpers';

test.beforeEach(async ({ page }) => {
  await page.goto('/pantry');
});

test('an edited pantry is what gets solved', async ({ page }) => {
  // Without dough, the only dish the stock allows is one salad, which feeds 3.
  await page.getByLabel('Dough').fill('0');
  await page.getByRole('button', { name: 'Save pantry' }).click();
  await expect(page.getByText('Pantry saved.')).toBeVisible();

  await openScreen(page, 'Solve');
  const result = await solve(page);

  await expect(result.locator('.total')).toContainText('3 people fed');
  await expect(result.locator('table').first().locator('tbody th')).toHaveText(['Salad']);
});

test('resetting brings back the default stock', async ({ page }) => {
  await page.getByLabel('Dough').fill('0');
  await page.getByRole('button', { name: 'Save pantry' }).click();

  await page.getByRole('button', { name: 'Reset to default' }).click();
  await expect(page.getByLabel('Dough')).toHaveValue('10');

  await openScreen(page, 'Solve');
  const result = await solve(page);

  await expect(result.locator('.total')).toContainText('12 people fed');
});

test('a negative quantity shows an error next to the field', async ({ page }) => {
  await page.getByLabel('Cheese').fill('-1');
  await page.getByRole('button', { name: 'Save pantry' }).click();

  await expect(page.getByLabel('Cheese')).toHaveAttribute('aria-invalid', 'true');
  await expect(page.locator('[id="error-Cheese"]')).toBeVisible();
  await expect(page.getByText('Pantry saved.')).toBeHidden();
});
