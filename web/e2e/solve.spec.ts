import { expect, test } from '@playwright/test';
import { solve } from './helpers';

test.beforeEach(async ({ page }) => {
  await page.goto('/solve');
});

test('finds the reference answer: 12 people, proven best, five plans', async ({ page }) => {
  const result = await solve(page);

  await expect(result.locator('.total')).toContainText('12 people fed');
  await expect(result.getByText('Proven best possible')).toBeVisible();
  // The recommended plan, plus four others that tie with it.
  await expect(result.locator('.plans li')).toHaveCount(4);
});

for (const solver of ['dynamic-programming', 'exhaustive']) {
  test(`gets the same answer from ${solver}`, async ({ page }) => {
    await page.getByLabel('Solver').selectOption(solver);
    const result = await solve(page);

    await expect(result.locator('.total')).toContainText('12 people fed');
    await expect(result.getByText(solver, { exact: true })).toBeVisible();
  });
}

test('labels a greedy answer as an estimate', async ({ page }) => {
  await page.getByLabel('Solver').selectOption('greedy-biggest-dish');
  const result = await solve(page);

  await expect(result.locator('.total')).toContainText('11 people fed');
  await expect(result.getByText('Estimate, not proven best')).toBeVisible();
});

test('recommends a different plan when the tie-break changes', async ({ page }) => {
  await page.getByLabel('Tie-break').selectOption('fewest-dishes');
  const result = await solve(page);

  await expect(result.getByText('fewest-dishes', { exact: true })).toBeVisible();
  await expect(result.locator('table').first().locator('tbody th')).toHaveText([
    'Sandwich',
    'Pasta',
    'Pizza',
  ]);
});
