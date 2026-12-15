import { TestBed } from '@angular/core/testing';
import { NEVER, of, throwError } from 'rxjs';
import { RecipeOptimiserApi } from '../../core/api/recipe-optimiser-api';
import { ApiError } from '../../core/models/api-error';
import { CheckRequest, CheckResponse, OptimiseResponse } from '../../core/models/api.models';
import { OptimiserStore } from '../../state/optimiser.store';
import { PlanBuilderPage } from './plan-builder-page';

const solvers = { solvers: [], tieBreakRules: [], defaultSolver: 'x', defaultTieBreak: 'y' };

const recipes = [
  { name: 'Pie', feeds: 3, ingredients: { Dough: 2 } },
  { name: 'Burger', feeds: 1, ingredients: { Dough: 1, Meat: 1 } },
];

const feasible: CheckResponse = {
  isFeasible: true,
  peopleFed: 6,
  ingredients: [
    { ingredient: 'Dough', available: 10, used: 4, leftover: 6, shortfall: 0 },
    { ingredient: 'Meat', available: 2, used: 0, leftover: 2, shortfall: 0 },
  ],
  shortages: [],
};

const infeasible: CheckResponse = {
  isFeasible: false,
  peopleFed: 0,
  ingredients: [
    { ingredient: 'Dough', available: 10, used: 12, leftover: 0, shortfall: 2 },
    { ingredient: 'Meat', available: 2, used: 0, leftover: 2, shortfall: 0 },
  ],
  shortages: [{ ingredient: 'Dough', available: 10, used: 12, leftover: 0, shortfall: 2 }],
};

async function setUp(check: (r: CheckRequest) => unknown = () => of(feasible)) {
  const checkSpy = vi.fn(check);
  TestBed.configureTestingModule({
    providers: [
      {
        provide: RecipeOptimiserApi,
        useValue: {
          getRecipes: () => of(recipes),
          getPantry: () => of({ pantry: { Dough: 10, Meat: 2 } }),
          getSolvers: () => of(solvers),
          check: checkSpy,
          optimise: () =>
            of({
              optimalPlans: [{ counts: { Pie: 3, Burger: 1 } }],
            } as unknown as OptimiseResponse),
        },
      },
    ],
  });

  const store = TestBed.inject(OptimiserStore);
  store.loadReferenceData();
  const fixture = TestBed.createComponent(PlanBuilderPage);
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;

  const input = (name: string) => element.querySelector<HTMLInputElement>(`#count-${name}`)!;
  const type = async (name: string, value: string) => {
    const field = input(name);
    field.value = value;
    field.dispatchEvent(new Event('input'));
    field.dispatchEvent(new Event('blur'));
    await fixture.whenStable();
  };
  const click = async (text: string) => {
    Array.from(element.querySelectorAll('button'))
      .find((b) => b.textContent?.includes(text))!
      .click();
    await fixture.whenStable();
  };

  return { store, fixture, element, checkSpy, input, type, click };
}

describe('PlanBuilderPage', () => {
  it('shows a field per recipe, starting at zero', async () => {
    const { input } = await setUp();

    expect(input('Pie').value).toBe('0');
    expect(input('Burger').value).toBe('0');
  });

  it('sends the plan and the saved pantry to be checked', async () => {
    const { checkSpy, type, click } = await setUp();

    await type('Pie', '2');
    await click('Check plan');

    expect(checkSpy).toHaveBeenCalledWith({
      pantry: { Dough: 10, Meat: 2 },
      counts: { Pie: 2, Burger: 0 },
    });
  });

  it('says a plan that can be cooked feeds how many people', async () => {
    const { element, type, click } = await setUp();

    await type('Pie', '2');
    await click('Check plan');

    expect(element.querySelector('.verdict')?.textContent?.replace(/\s+/g, ' ').trim()).toBe(
      'This plan can be cooked and feeds 6 people.',
    );
    expect(element.querySelectorAll('tbody tr')).toHaveLength(2);
    expect(element.querySelector('tr.short')).toBeNull();
  });

  it('names what is missing when a plan cannot be cooked', async () => {
    const { element, type, click } = await setUp(() => of(infeasible));

    await type('Pie', '6');
    await click('Check plan');

    expect(element.querySelector('.verdict')?.textContent?.replace(/\s+/g, ' ').trim()).toBe(
      'This plan cannot be cooked. Missing: 2 Dough.',
    );
    const short = element.querySelectorAll('tr.short');
    expect(short).toHaveLength(1);
    expect(short[0].textContent).toContain('Dough');
  });

  it('does not check while a count is invalid', async () => {
    const { element, checkSpy, type, click } = await setUp();

    await type('Pie', '-1');
    await click('Check plan');

    expect(element.querySelector('#error-Pie')?.textContent).toBe('Cannot be negative.');
    expect(checkSpy).not.toHaveBeenCalled();
  });

  it('rejects fractions and empty counts', async () => {
    const { element, type } = await setUp();

    await type('Pie', '1.5');
    expect(element.querySelector('#error-Pie')?.textContent).toBe('Use a whole number.');

    await type('Burger', '');
    expect(element.querySelector('#error-Burger')?.textContent).toBe('Enter a number.');
  });

  it('drops an out-of-date result as soon as the plan is edited', async () => {
    const { element, type, click } = await setUp();

    await type('Pie', '2');
    await click('Check plan');
    expect(element.querySelector('.outcome')).not.toBeNull();

    await type('Pie', '3');

    expect(element.querySelector('.outcome')).toBeNull();
  });

  it('disables the button while checking', async () => {
    const { element, click } = await setUp(() => NEVER);

    await click('Check plan');

    const button = element.querySelector<HTMLButtonElement>('button[type="submit"]')!;
    expect(button.disabled).toBe(true);
    expect(button.textContent).toContain('Checking…');
  });

  it('leaves the explanation of a failed check to the app banner', async () => {
    const { element, store, click } = await setUp(() =>
      throwError(() => new ApiError('Unknown recipe.', 400)),
    );

    await click('Check plan');

    expect(element.querySelector('.outcome')).toBeNull();
    expect(store.error()?.message).toBe('Unknown recipe.');
  });

  it('can only use the best plan once Solve has found one', async () => {
    const { store, input, click, element, fixture } = await setUp();
    const useBest = () =>
      Array.from(element.querySelectorAll('button')).find((b) =>
        b.textContent?.includes('Use the best plan'),
      )!;
    expect(useBest().disabled).toBe(true);

    store.optimise();
    await fixture.whenStable();
    expect(useBest().disabled).toBe(false);
    await click('Use the best plan');

    expect(input('Pie').value).toBe('3');
    expect(input('Burger').value).toBe('1');
  });

  it('clears every count', async () => {
    const { input, type, click } = await setUp();

    await type('Pie', '4');
    await click('Clear');

    expect(input('Pie').value).toBe('0');
  });
});
