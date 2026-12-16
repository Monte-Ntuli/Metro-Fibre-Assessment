import { expect, test } from '@playwright/test';

test('opens on the recipes served by the API', async ({ page }) => {
  await page.goto('/');

  await expect(page).toHaveURL(/\/recipes$/);
  await expect(page.locator('.recipes h3')).toHaveText([
    'Burger',
    'Pie',
    'Sandwich',
    'Pasta',
    'Salad',
    'Pizza',
  ]);
});

test('offers a retry when the API cannot be reached', async ({ page }) => {
  await page.route('**/api/v1/**', (route) => route.abort());
  await page.goto('/recipes');
  await expect(page.getByText('The recipes could not be loaded.')).toBeVisible();

  await page.unroute('**/api/v1/**');
  await page.getByRole('button', { name: 'Try again' }).click();

  await expect(page.getByRole('heading', { name: 'Pizza' })).toBeVisible();
});
