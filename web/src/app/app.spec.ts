import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of, throwError } from 'rxjs';
import { routes } from './app.routes';
import { App } from './app';
import { RecipeOptimiserApi } from './core/api/recipe-optimiser-api';
import { ApiError } from './core/models/api-error';

function setUp(api: Partial<Record<keyof RecipeOptimiserApi, unknown>>) {
  TestBed.configureTestingModule({
    imports: [App],
    providers: [provideRouter(routes), { provide: RecipeOptimiserApi, useValue: api }],
  });

  const fixture = TestBed.createComponent(App);
  return { fixture, element: fixture.nativeElement as HTMLElement };
}

const working = {
  getRecipes: () => of([]),
  getPantry: () => of({ pantry: {} }),
  getSolvers: () =>
    of({ solvers: [], tieBreakRules: [], defaultSolver: 'x', defaultTieBreak: 'y' }),
};

describe('App', () => {
  it('shows the title and a link to every screen', async () => {
    const { fixture, element } = setUp(working);
    await fixture.whenStable();

    expect(element.querySelector('h1')?.textContent).toContain('Recipe Optimiser');
    expect(Array.from(element.querySelectorAll('nav a')).map((a) => a.textContent?.trim())).toEqual(
      ['Recipes', 'Pantry', 'Solve', 'Plan builder'],
    );
    expect(element.querySelector('[role="alert"]')).toBeNull();
  });

  it('shows a friendly message when the API cannot be reached, and can dismiss it', async () => {
    const { fixture, element } = setUp({
      ...working,
      getRecipes: () => throwError(() => new ApiError('Cannot reach the server.', 0)),
    });
    await fixture.whenStable();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'Cannot reach the server.',
    );

    element.querySelector<HTMLButtonElement>('[role="alert"] button')?.click();
    await fixture.whenStable();

    expect(element.querySelector('[role="alert"]')).toBeNull();
  });

  it('routes to each screen, and shows a page for unknown addresses', async () => {
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), { provide: RecipeOptimiserApi, useValue: working }],
    });
    const harness = await RouterTestingHarness.create();

    expect(await harness.navigateByUrl('/')).toBeTruthy();
    expect(TestBed.inject(Router).url).toBe('/recipes');

    for (const [url, heading] of [
      ['/pantry', 'Pantry'],
      ['/solve', 'Solve'],
      ['/plan-builder', 'Plan builder'],
      ['/nowhere', 'Page not found'],
    ]) {
      await harness.navigateByUrl(url);
      expect(harness.routeNativeElement?.querySelector('h2')?.textContent).toBe(heading);
    }
  });
});
