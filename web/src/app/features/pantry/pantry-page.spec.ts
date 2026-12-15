import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { RecipeOptimiserApi } from '../../core/api/recipe-optimiser-api';
import { ApiError } from '../../core/models/api-error';
import { OptimiserStore } from '../../state/optimiser.store';
import { PantryPage } from './pantry-page';

const solvers = { solvers: [], tieBreakRules: [], defaultSolver: 'x', defaultTieBreak: 'y' };

async function setUp(api: Record<string, unknown> = {}) {
  TestBed.configureTestingModule({
    providers: [
      {
        provide: RecipeOptimiserApi,
        useValue: {
          getRecipes: () => of([]),
          getPantry: () => of({ pantry: { Cucumber: 2, Dough: 10 } }),
          getSolvers: () => of(solvers),
          ...api,
        },
      },
    ],
  });

  const store = TestBed.inject(OptimiserStore);
  store.loadReferenceData();
  const fixture = TestBed.createComponent(PantryPage);
  await fixture.whenStable();
  const element = fixture.nativeElement as HTMLElement;

  const input = (name: string) => element.querySelector<HTMLInputElement>(`#stock-${name}`)!;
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

  return { store, fixture, element, input, type, click };
}

describe('PantryPage', () => {
  it('shows one field per ingredient, filled with the default stock', async () => {
    const { input } = await setUp();

    expect(input('Cucumber').value).toBe('2');
    expect(input('Dough').value).toBe('10');
  });

  it('shows a failure with a way to try again when the pantry cannot be loaded', async () => {
    const { element } = await setUp({
      getPantry: () => throwError(() => new ApiError('Cannot reach the server.', 0)),
    });

    expect(element.textContent).toContain('The pantry could not be loaded.');
    expect(element.querySelector('app-load-state button')?.textContent).toContain('Try again');
  });

  it('says so when the pantry has no ingredients', async () => {
    const { element } = await setUp({ getPantry: () => of({ pantry: {} }) });

    expect(element.textContent).toContain('The pantry has no ingredients.');
  });

  it.each([
    ['', 'Enter a number.'],
    ['-3', 'Cannot be negative.'],
    ['1.5', 'Use a whole number.'],
    ['1000001', 'Cannot be more than 1,000,000.'],
  ])('shows "%s" as an inline error', async (value, message) => {
    const { element, type } = await setUp();

    await type('Cucumber', value);

    expect(element.querySelector('#error-Cucumber')?.textContent).toBe(message);
    expect(element.querySelector('#stock-Cucumber')?.getAttribute('aria-invalid')).toBe('true');
  });

  it('does not save while a quantity is invalid', async () => {
    const { store, type, click } = await setUp();

    await type('Cucumber', '-1');
    await click('Save pantry');

    expect(store.pantry()).toEqual({ Cucumber: 2, Dough: 10 });
  });

  it('saves valid quantities to the shared pantry and confirms it', async () => {
    const { store, element, type, click } = await setUp();

    await type('Cucumber', '5');
    expect(element.textContent).toContain('Unsaved changes');

    await click('Save pantry');

    expect(store.pantry()).toEqual({ Cucumber: 5, Dough: 10 });
    expect(element.querySelector('.saved')?.textContent).toContain('Pantry saved.');
  });

  it('accepts zero stock', async () => {
    const { store, element, type, click } = await setUp();

    await type('Dough', '0');
    await click('Save pantry');

    expect(element.querySelector('.error')).toBeNull();
    expect(store.pantry()['Dough']).toBe(0);
  });

  it('resets the form and the shared pantry to the default stock', async () => {
    const { store, input, type, click } = await setUp();

    await type('Cucumber', '5');
    await click('Save pantry');
    await click('Reset to default');

    expect(store.pantry()).toEqual({ Cucumber: 2, Dough: 10 });
    expect(input('Cucumber').value).toBe('2');
  });
});
