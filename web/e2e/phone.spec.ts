import { expect, test } from '@playwright/test';
import { openScreen, solve } from './helpers';

test.use({ viewport: { width: 390, height: 844 } });

test('every screen fits a phone without scrolling sideways', async ({ page }) => {
  const expectNoSidewaysScroll = async (screen: string) => {
    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
    );
    expect(overflow, `${screen} is wider than the phone`).toBeLessThanOrEqual(0);
  };

  await page.goto('/recipes');
  await expect(page.getByRole('heading', { name: 'Pizza' })).toBeVisible();
  await expectNoSidewaysScroll('Recipes');

  await openScreen(page, 'Pantry');
  await expect(page.getByLabel('Dough')).toBeVisible();
  await expectNoSidewaysScroll('Pantry');

  await openScreen(page, 'Solve');
  await solve(page);
  await expectNoSidewaysScroll('Solve, with a result');

  await openScreen(page, 'Plan builder');
  await page.getByRole('button', { name: 'Use the best plan from Solve' }).click();
  await page.getByRole('button', { name: 'Check plan' }).click();
  await expect(page.getByRole('region', { name: 'Check result' })).toBeVisible();
  await expectNoSidewaysScroll('Plan builder, with a result');
});
