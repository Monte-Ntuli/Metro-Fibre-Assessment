import { expect, test } from '@playwright/test';

test.beforeEach(async ({ page }) => {
  await page.goto('/solve');
});

test('finds dishes for exactly the number of people asked for', async ({ page }) => {
  await page.getByLabel('People to feed').fill('7');
  await page.getByRole('button', { name: 'Find the dishes' }).click();

  const result = page.getByRole('region', { name: 'Plan for the number of people' });
  await expect(result.locator('.total')).toContainText('7 people fed');
  await expect(result.getByText('Exactly the 7 you asked for')).toBeVisible();
});

test('gives the closest plan when the pantry cannot feed that many', async ({ page }) => {
  await page.getByLabel('People to feed').fill('50');
  await page.getByRole('button', { name: 'Find the dishes' }).click();

  const result = page.getByRole('region', { name: 'Plan for the number of people' });
  await expect(result.locator('.total')).toContainText('12 people fed');
  await expect(result.getByText('Closest possible to 50, not exactly that')).toBeVisible();
});
