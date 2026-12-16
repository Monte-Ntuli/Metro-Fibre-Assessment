import { expect, test } from '@playwright/test';
import { openScreen, solve } from './helpers';

test('says a plan can be cooked when the stock is enough', async ({ page }) => {
  await page.goto('/plan-builder');
  await page.getByLabel('Pizza').fill('2');
  await page.getByRole('button', { name: 'Check plan' }).click();

  await expect(page.getByRole('region', { name: 'Check result' })).toContainText(
    'This plan can be cooked and feeds 8 people.',
  );
});

test('names what is missing when the stock is not enough', async ({ page }) => {
  await page.goto('/plan-builder');
  await page.getByLabel('Pizza').fill('3');
  await page.getByRole('button', { name: 'Check plan' }).click();

  const result = page.getByRole('region', { name: 'Check result' });
  await expect(result).toContainText('This plan cannot be cooked.');
  await expect(result).toContainText('1 Cheese');
  await expect(result).toContainText('1 Olives');
});

test('the best plan from Solve can be carried over and checked', async ({ page }) => {
  await page.goto('/solve');
  await solve(page);

  await openScreen(page, 'Plan builder');
  await page.getByRole('button', { name: 'Use the best plan from Solve' }).click();
  await page.getByRole('button', { name: 'Check plan' }).click();

  await expect(page.getByRole('region', { name: 'Check result' })).toContainText(
    'This plan can be cooked and feeds 12 people.',
  );
});
