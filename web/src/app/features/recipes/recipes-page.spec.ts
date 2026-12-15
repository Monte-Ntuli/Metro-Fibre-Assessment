import { TestBed } from '@angular/core/testing';
import { NEVER, of, throwError } from 'rxjs';
import { RecipeOptimiserApi } from '../../core/api/recipe-optimiser-api';
import { ApiError } from '../../core/models/api-error';
import { Recipe } from '../../core/models/api.models';
import { OptimiserStore } from '../../state/optimiser.store';
import { RecipesPage } from './recipes-page';

const solvers = { solvers: [], tieBreakRules: [], defaultSolver: 'x', defaultTieBreak: 'y' };

const recipes: Recipe[] = [
  { name: 'Burger', feeds: 1, ingredients: { Meat: 1, Cheese: 1 } },
  { name: 'Pie', feeds: 3, ingredients: { Dough: 2 } },
];

async function setUp(getRecipes: () => unknown) {
  TestBed.configureTestingModule({
    providers: [
      {
        provide: RecipeOptimiserApi,
        useValue: {
          getRecipes,
          getPantry: () => of({ pantry: {} }),
          getSolvers: () => of(solvers),
        },
      },
    ],
  });

  TestBed.inject(OptimiserStore).loadReferenceData();
  const fixture = TestBed.createComponent(RecipesPage);
  await fixture.whenStable();
  return fixture.nativeElement as HTMLElement;
}

describe('RecipesPage', () => {
  it('lists every recipe with how many it feeds and its ingredients', async () => {
    const element = await setUp(() => of(recipes));

    const cards = element.querySelectorAll('.recipes > li');
    expect(cards).toHaveLength(2);
    expect(cards[0].querySelector('h3')?.textContent).toBe('Burger');
    expect(cards[0].querySelector('.feeds')?.textContent?.trim()).toBe('Feeds 1 person');
    expect(cards[1].querySelector('.feeds')?.textContent?.trim()).toBe('Feeds 3 people');
    expect(
      Array.from(cards[0].querySelectorAll('.ingredients li')).map((li) =>
        Array.from(li.querySelectorAll('span')).map((span) => span.textContent),
      ),
    ).toEqual([
      ['Meat', '1'],
      ['Cheese', '1'],
    ]);
  });

  it('says so when there are no recipes', async () => {
    const element = await setUp(() => of([]));

    expect(element.textContent).toContain('There are no recipes to show.');
  });

  it('shows a failure with a way to try again', async () => {
    const element = await setUp(() =>
      throwError(() => new ApiError('Cannot reach the server.', 0)),
    );

    expect(element.textContent).toContain('The recipes could not be loaded.');
    expect(element.querySelector('button')?.textContent).toContain('Try again');
  });

  it('shows a loading note while the recipes are on the way', async () => {
    const element = await setUp(() => NEVER);

    expect(element.textContent).toContain('Loading…');
  });
});
