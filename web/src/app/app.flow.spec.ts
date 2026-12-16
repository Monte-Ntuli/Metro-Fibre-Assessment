import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of, throwError } from 'rxjs';
import { App } from './app';
import { routes } from './app.routes';
import { RecipeOptimiserApi } from './core/api/recipe-optimiser-api';
import { ApiError } from './core/models/api-error';
import { CheckRequest, OptimiseRequest, OptimiseResponse } from './core/models/api.models';

const recipes = [
  { name: 'Pie', feeds: 3, ingredients: { Dough: 2 } },
  { name: 'Burger', feeds: 1, ingredients: { Dough: 1, Meat: 1 } },
];

const optimised: OptimiseResponse = {
  solver: 'branch-and-bound',
  tieBreak: 'fewest-leftovers',
  isOptimal: true,
  peopleFed: 7,
  solveTimeMilliseconds: 1,
  nodesVisited: 3,
  bestPlan: { dishes: [{ recipe: 'Pie', count: 2, peopleFed: 6 }], ingredients: [] },
  optimalPlans: [{ counts: { Pie: 2, Burger: 1 } }],
  bindingIngredients: [],
  extraUnitGains: [],
  explanation: 'Seven.',
};

/** The whole app, routed and rendered, with only the HTTP boundary faked. */
async function start(overrides: Record<string, unknown> = {}) {
  const api = {
    getRecipes: vi.fn(() => of(recipes)),
    getPantry: vi.fn(() => of({ pantry: { Dough: 10, Meat: 2 } })),
    getSolvers: vi.fn(() =>
      of({
        solvers: [{ name: 'branch-and-bound', isExact: true }],
        tieBreakRules: ['fewest-leftovers'],
        defaultSolver: 'branch-and-bound',
        defaultTieBreak: 'fewest-leftovers',
      }),
    ),
    optimise: vi.fn((_: OptimiseRequest) => of(optimised)),
    check: vi.fn((_: CheckRequest) =>
      of({ isFeasible: true, peopleFed: 7, ingredients: [], shortages: [] }),
    ),
    ...overrides,
  };

  TestBed.configureTestingModule({
    providers: [provideRouter(routes), { provide: RecipeOptimiserApi, useValue: api }],
  });

  const harness = await RouterTestingHarness.create();
  const app = TestBed.createComponent(App);
  await app.whenStable();
  const root = app.nativeElement as HTMLElement;

  const go = async (url: string) => {
    await harness.navigateByUrl(url);
    app.detectChanges();
    await app.whenStable();
    return root;
  };
  const type = async (selector: string, value: string) => {
    const field = root.querySelector<HTMLInputElement>(selector)!;
    field.value = value;
    field.dispatchEvent(new Event('input'));
    field.dispatchEvent(new Event('blur'));
    await app.whenStable();
  };
  const click = async (text: string) => {
    Array.from(root.querySelectorAll('button'))
      .find((b) => b.textContent?.includes(text))!
      .click();
    await app.whenStable();
  };

  return { api, root, go, type, click, app };
}

describe('Using the app across screens', () => {
  it('loads the reference data once, however many screens are visited', async () => {
    const { api, go } = await start();

    for (const url of ['/recipes', '/pantry', '/solve', '/plan-builder', '/recipes']) {
      await go(url);
    }

    expect(api.getRecipes).toHaveBeenCalledTimes(1);
    expect(api.getPantry).toHaveBeenCalledTimes(1);
    expect(api.getSolvers).toHaveBeenCalledTimes(1);
  });

  it('solves with the pantry saved on the Pantry screen', async () => {
    const { api, go, type, click } = await start();

    await go('/pantry');
    await type('#stock-Dough', '4');
    await click('Save pantry');
    await go('/solve');
    await click('Solve');

    expect(api.optimise).toHaveBeenCalledWith(
      expect.objectContaining({ pantry: { Dough: 4, Meat: 2 } }),
    );
  });

  it('keeps the Solve result when the user leaves the screen and comes back', async () => {
    const { go, click } = await start();

    await go('/solve');
    await click('Solve');
    expect((await go('/recipes')).textContent).not.toContain('Seven.');

    expect((await go('/solve')).textContent).toContain('Seven.');
  });

  it('carries the best plan from Solve into the Plan builder, and checks it', async () => {
    const { api, go, click, root } = await start();

    await go('/solve');
    await click('Solve');
    await go('/plan-builder');
    await click('Use the best plan from Solve');
    expect(root.querySelector<HTMLInputElement>('#count-Pie')!.value).toBe('2');

    await click('Check plan');

    expect(api.check).toHaveBeenCalledWith({
      pantry: { Dough: 10, Meat: 2 },
      counts: { Pie: 2, Burger: 1 },
    });
  });

  it('recovers when the first load fails and the user presses Try again', async () => {
    let working = false;
    const { go, click, root } = await start({
      getRecipes: vi.fn(() =>
        working ? of(recipes) : throwError(() => new ApiError('Cannot reach the server.', 0)),
      ),
    });

    await go('/recipes');
    expect(root.textContent).toContain('The recipes could not be loaded.');

    working = true;
    await click('Try again');

    expect(root.querySelectorAll('.recipes > li')).toHaveLength(2);
  });

  it('shows a failed solve in the banner without losing the pantry the user entered', async () => {
    const { go, type, click, root } = await start({
      optimise: vi.fn(() => throwError(() => new ApiError('That problem is too large.', 422))),
    });

    await go('/pantry');
    await type('#stock-Dough', '4');
    await click('Save pantry');
    await go('/solve');
    await click('Solve');

    expect(root.querySelector('[role="alert"]')?.textContent).toContain('too large');
    await go('/pantry');
    expect(root.querySelector<HTMLInputElement>('#stock-Dough')!.value).toBe('4');
  });

  it('marks the current screen in the navigation', async () => {
    const { go, root } = await start();

    await go('/pantry');

    const active = Array.from(root.querySelectorAll('nav a.active')).map((a) => a.textContent);
    expect(active).toEqual(['Pantry']);
  });

  it('offers a way back from an unknown address', async () => {
    const { go, root } = await start();

    await go('/nowhere');
    expect(root.textContent).toContain('Page not found');

    root.querySelector<HTMLAnchorElement>('main a')!.click();
    await TestBed.inject(Router).navigateByUrl('/recipes');

    expect(TestBed.inject(Router).url).toBe('/recipes');
  });
});
