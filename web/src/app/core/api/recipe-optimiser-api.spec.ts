import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from './api-base-url';
import { RecipeOptimiserApi } from './recipe-optimiser-api';

describe('RecipeOptimiserApi', () => {
  let api: RecipeOptimiserApi;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: 'http://api.test/api/v1' },
      ],
    });
    api = TestBed.inject(RecipeOptimiserApi);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('gets the recipes', () => {
    const recipes = [{ name: 'Pie', feeds: 1, ingredients: { Dough: 2 } }];
    let result: unknown;
    api.getRecipes().subscribe((value) => (result = value));

    const request = backend.expectOne('http://api.test/api/v1/recipes');
    expect(request.request.method).toBe('GET');
    request.flush(recipes);

    expect(result).toEqual(recipes);
  });

  it('gets the default pantry', () => {
    api.getPantry().subscribe();

    backend.expectOne('http://api.test/api/v1/pantry').flush({ pantry: { Dough: 10 } });
  });

  it('gets the solvers and tie-break rules', () => {
    api.getSolvers().subscribe();

    backend.expectOne('http://api.test/api/v1/solvers').flush({
      solvers: [],
      tieBreakRules: [],
      defaultSolver: 'branch-and-bound',
      defaultTieBreak: 'fewest-leftovers',
    });
  });

  it('posts an optimise request as it was given', () => {
    const body = { pantry: { Dough: 10 }, solver: 'exhaustive', tieBreak: 'most-variety' };
    api.optimise(body).subscribe();

    const request = backend.expectOne('http://api.test/api/v1/meal-plans/optimise');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(body);
    request.flush({});
  });

  it('posts a check request as it was given', () => {
    const body = { pantry: { Dough: 10 }, counts: { Pie: 2 } };
    api.check(body).subscribe();

    const request = backend.expectOne('http://api.test/api/v1/meal-plans/check');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(body);
    request.flush({});
  });

  it('posts a request to feed a set number of people as it was given', () => {
    const body = { people: 7, pantry: { Dough: 10 }, tieBreak: 'most-variety' };
    api.forPeople(body).subscribe();

    const request = backend.expectOne('http://api.test/api/v1/meal-plans/for-people');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(body);
    request.flush({});
  });

  it('uses the environment address unless told otherwise', () => {
    TestBed.resetTestingModule();

    expect(TestBed.inject(API_BASE_URL)).toBe('http://localhost:5183/api/v1');
  });
});
