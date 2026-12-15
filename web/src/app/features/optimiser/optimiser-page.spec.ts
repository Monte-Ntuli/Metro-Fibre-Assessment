import { TestBed } from '@angular/core/testing';
import { NEVER, of, throwError } from 'rxjs';
import { RecipeOptimiserApi } from '../../core/api/recipe-optimiser-api';
import { ApiError } from '../../core/models/api-error';
import {
  OptimiseRequest,
  OptimiseResponse,
  TargetRequest,
  TargetResponse,
} from '../../core/models/api.models';
import { OptimiserStore } from '../../state/optimiser.store';
import { OptimiserPage } from './optimiser-page';
import { describePlan } from './result-view';

const solvers = {
  solvers: [
    { name: 'BranchAndBound', isExact: true },
    { name: 'GreedyRatio', isExact: false },
  ],
  tieBreakRules: ['FewestLeftovers', 'MostVariety'],
  defaultSolver: 'BranchAndBound',
  defaultTieBreak: 'FewestLeftovers',
};

const response: OptimiseResponse = {
  solver: 'BranchAndBound',
  tieBreak: 'FewestLeftovers',
  isOptimal: true,
  peopleFed: 12,
  solveTimeMilliseconds: 0.4,
  nodesVisited: 52,
  bestPlan: {
    dishes: [
      { recipe: 'Pie', count: 2, peopleFed: 6 },
      { recipe: 'Burger', count: 0, peopleFed: 0 },
    ],
    ingredients: [
      { ingredient: 'Dough', available: 10, used: 8, leftover: 2, shortfall: 0 },
      { ingredient: 'Cheese', available: 8, used: 8, leftover: 0, shortfall: 0 },
    ],
  },
  optimalPlans: [{ counts: { Pie: 2, Burger: 0 } }, { counts: { Pie: 1, Burger: 2 } }],
  bindingIngredients: ['Cheese'],
  extraUnitGains: [{ ingredient: 'Cheese', extraPeopleFed: 1 }],
  explanation: 'This plan feeds 12 people.',
};

const target: TargetResponse = {
  targetPeople: 7,
  isExactMatch: true,
  peopleFed: 7,
  maxPeopleFed: 12,
  tieBreak: 'FewestLeftovers',
  solveTimeMilliseconds: 0.2,
  nodesVisited: 90,
  bestPlan: {
    dishes: [
      { recipe: 'Pie', count: 2, peopleFed: 6 },
      { recipe: 'Burger', count: 1, peopleFed: 1 },
    ],
    ingredients: [{ ingredient: 'Dough', available: 10, used: 5, leftover: 5, shortfall: 0 }],
  },
  otherPlans: [{ counts: { Pie: 1, Burger: 4 } }],
  explanation: 'This plan feeds exactly 7 people.',
};

async function setUp(
  optimise: (r: OptimiseRequest) => unknown = () => of(response),
  forPeople: (r: TargetRequest) => unknown = () => of(target),
) {
  const optimiseSpy = vi.fn(optimise);
  const forPeopleSpy = vi.fn(forPeople);
  TestBed.configureTestingModule({
    providers: [
      {
        provide: RecipeOptimiserApi,
        useValue: {
          getRecipes: () => of([]),
          getPantry: () => of({ pantry: { Dough: 10 } }),
          getSolvers: () => of(solvers),
          optimise: optimiseSpy,
          forPeople: forPeopleSpy,
        },
      },
    ],
  });

  TestBed.inject(OptimiserStore).loadReferenceData();
  const fixture = TestBed.createComponent(OptimiserPage);
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;

  const solve = async () => {
    element.querySelectorAll<HTMLButtonElement>('button[type="submit"]')[1].click();
    await fixture.whenStable();
  };
  const pick = async (id: string, value: string) => {
    const select = element.querySelector<HTMLSelectElement>(`#${id}`)!;
    select.value = value;
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();
  };

  return {
    element,
    optimiseSpy,
    forPeopleSpy,
    fixture,
    solve,
    pick,
    store: TestBed.inject(OptimiserStore),
  };
}

describe('OptimiserPage', () => {
  it('offers the solvers and tie-break rules, starting on the API defaults', async () => {
    const { element } = await setUp();

    const solver = element.querySelector<HTMLSelectElement>('#solver')!;
    expect(Array.from(solver.options).map((o) => o.text.trim())).toEqual([
      'BranchAndBound',
      'GreedyRatio (estimate)',
    ]);
    expect(solver.value).toBe('BranchAndBound');
    expect(element.querySelector<HTMLSelectElement>('#tie-break')!.value).toBe('FewestLeftovers');
    expect(element.textContent).toContain('Press Solve to see the result.');
  });

  it('solves with the saved pantry and the chosen options', async () => {
    const { optimiseSpy, solve, pick } = await setUp();

    await pick('tie-break', 'MostVariety');
    await solve();

    expect(optimiseSpy).toHaveBeenCalledWith({
      pantry: { Dough: 10 },
      solver: 'BranchAndBound',
      tieBreak: 'MostVariety',
    });
  });

  it('shows the total, the dishes made, the ingredients and the explanation', async () => {
    const { element, solve } = await setUp();

    await solve();

    expect(element.querySelector('.total')?.textContent?.replace(/\s+/g, ' ').trim()).toBe(
      '12 people fed',
    );
    expect(element.querySelector('.badge')?.textContent).toContain('Proven best possible');
    expect(element.querySelector('.explanation')?.textContent).toBe('This plan feeds 12 people.');

    const rows = Array.from(element.querySelectorAll('tbody tr'));
    // Pie (made), then the two ingredients: a dish that is not made is left out.
    expect(rows).toHaveLength(3);
    expect(rows[0].textContent).toContain('Pie');
    expect(element.querySelector('table')?.textContent).not.toContain('Burger');
  });

  it('marks the limiting ingredients, and shows what one more would feed', async () => {
    const { element, solve } = await setUp();

    await solve();

    const limiting = element.querySelectorAll('tr.limiting');
    expect(limiting).toHaveLength(1);
    expect(limiting[0].textContent).toContain('Cheese');
    expect(element.querySelector('.gains')?.textContent).toContain('One more Cheese feeds');
  });

  it('lists the other plans that feed just as many people', async () => {
    const { element, solve } = await setUp();

    await solve();

    expect(Array.from(element.querySelectorAll('.plans li')).map((li) => li.textContent)).toEqual([
      'Pie × 1, Burger × 2',
    ]);
  });

  it('says an estimate is not proven, and explains the tie-break does not change it', async () => {
    const { element, solve, pick } = await setUp(() =>
      of({ ...response, isOptimal: false, optimalPlans: [], extraUnitGains: [] }),
    );

    await pick('solver', 'GreedyRatio');
    await solve();

    expect(element.textContent).toContain('so the tie-break does not change its result');
    expect(element.querySelector('.badge')?.textContent).toContain('Estimate, not proven best');
    expect(element.querySelector('.plans')).toBeNull();
    expect(element.querySelector('.gains')).toBeNull();
  });

  it('disables the button while solving', async () => {
    const { element, solve } = await setUp(() => NEVER);

    await solve();

    const button = element.querySelectorAll<HTMLButtonElement>('button[type="submit"]')[1];
    expect(button.disabled).toBe(true);
    expect(button.textContent).toContain('Solving…');
  });

  it('shows no result, and lets the app banner explain, when solving fails', async () => {
    const { element, solve, store } = await setUp(() =>
      throwError(() => new ApiError('That problem is too large.', 422)),
    );

    await solve();

    expect(element.querySelector('.result')).toBeNull();
    expect(store.error()?.message).toBe('That problem is too large.');
  });

  it('says so when nothing can be cooked', async () => {
    const { element, solve } = await setUp(() =>
      of({
        ...response,
        peopleFed: 0,
        bestPlan: { dishes: [], ingredients: [] },
        optimalPlans: [{ counts: {} }],
        bindingIngredients: [],
        extraUnitGains: [],
      }),
    );

    await solve();

    expect(element.textContent).toContain('Nothing can be cooked with this pantry.');
  });
});

describe('OptimiserPage feeding a set number of people', () => {
  const ask = async (ctx: Awaited<ReturnType<typeof setUp>>, value: string) => {
    const field = ctx.element.querySelector<HTMLInputElement>('#people')!;
    field.value = value;
    field.dispatchEvent(new Event('input'));
    field.dispatchEvent(new Event('blur'));
    await ctx.fixture.whenStable();
  };
  const find = async (ctx: Awaited<ReturnType<typeof setUp>>) => {
    ctx.element.querySelectorAll<HTMLButtonElement>('button[type="submit"]')[0].click();
    await ctx.fixture.whenStable();
  };

  it('sends the number of people with the saved pantry and tie-break', async () => {
    const ctx = await setUp();

    await ask(ctx, '7');
    await find(ctx);

    expect(ctx.forPeopleSpy).toHaveBeenCalledWith({
      people: 7,
      pantry: { Dough: 10 },
      tieBreak: 'FewestLeftovers',
    });
  });

  it('shows the dishes, and that it is exactly the number asked for', async () => {
    const ctx = await setUp();

    await ask(ctx, '7');
    await find(ctx);

    const view = ctx.element.querySelector('app-target-result-view')!;
    expect(view.querySelector('.total')?.textContent?.replace(/\s+/g, ' ').trim()).toBe(
      '7 people fed',
    );
    expect(view.querySelector('.badge')?.textContent).toContain('Exactly the 7 you asked for');
    expect(view.querySelectorAll('tbody tr')).toHaveLength(3);
    expect(view.querySelector('.plans')?.textContent).toContain('Pie × 1, Burger × 4');
    expect(view.querySelector('.most')?.textContent).toContain('most this pantry can feed is 12');
  });

  it('says when it can only get close', async () => {
    const ctx = await setUp(undefined, () =>
      of({ ...target, targetPeople: 50, isExactMatch: false, peopleFed: 12, otherPlans: [] }),
    );

    await ask(ctx, '50');
    await find(ctx);

    expect(ctx.element.querySelector('app-target-result-view .badge')?.textContent).toContain(
      'Closest possible to 50',
    );
  });

  it.each([
    ['', 'Enter how many people to feed.'],
    ['0', 'Enter at least 1.'],
    ['-2', 'Enter at least 1.'],
    ['2.5', 'Use a whole number.'],
    ['1000001', 'Cannot be more than 1,000,000.'],
  ])('rejects "%s" without asking the API', async (value, message) => {
    const ctx = await setUp();

    await ask(ctx, value);
    await find(ctx);

    expect(ctx.element.querySelector('#people-error')?.textContent).toBe(message);
    expect(ctx.forPeopleSpy).not.toHaveBeenCalled();
  });

  it('shows no result, and leaves the explanation to the app banner, when it fails', async () => {
    const ctx = await setUp(undefined, () =>
      throwError(() => new ApiError('That problem is too large.', 422)),
    );

    await ask(ctx, '7');
    await find(ctx);

    expect(ctx.element.querySelector('app-target-result-view')).toBeNull();
    expect(ctx.store.error()?.message).toBe('That problem is too large.');
  });
});

describe('describePlan', () => {
  it('names the dishes made and skips the rest', () => {
    expect(describePlan({ counts: { Pie: 2, Burger: 0, Salad: 1 } })).toBe('Pie × 2, Salad × 1');
  });

  it('says so for an empty plan', () => {
    expect(describePlan({ counts: { Pie: 0 } })).toBe('Nothing cooked');
  });
});
