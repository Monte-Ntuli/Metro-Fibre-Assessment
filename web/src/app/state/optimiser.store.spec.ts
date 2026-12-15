import { TestBed } from '@angular/core/testing';
import { Observable, Subject, of, throwError } from 'rxjs';
import { RecipeOptimiserApi } from '../core/api/recipe-optimiser-api';
import { ApiError } from '../core/models/api-error';
import {
  CheckRequest,
  CheckResponse,
  OptimiseRequest,
  OptimiseResponse,
  SolversResponse,
  TargetRequest,
  TargetResponse,
} from '../core/models/api.models';
import { OptimiserStore } from './optimiser.store';

const solvers: SolversResponse = {
  solvers: [
    { name: 'branch-and-bound', isExact: true },
    { name: 'greedy-ratio', isExact: false },
  ],
  tieBreakRules: ['fewest-leftovers', 'most-variety'],
  defaultSolver: 'branch-and-bound',
  defaultTieBreak: 'fewest-leftovers',
};

const recipes = [{ name: 'Pie', feeds: 1, ingredients: { Dough: 2, Meat: 2 } }];

const optimised = { peopleFed: 12, explanation: 'This plan feeds 12 people.' } as OptimiseResponse;

class FakeApi {
  getRecipes = vi.fn(() => of(recipes));
  getPantry = vi.fn(() => of({ pantry: { Dough: 10, Meat: 6 } }));
  getSolvers = vi.fn(() => of(solvers));
  optimise = vi.fn((_: OptimiseRequest): Observable<OptimiseResponse> => of(optimised));
  forPeople = vi.fn((_: TargetRequest) => of({ peopleFed: 7 } as unknown as TargetResponse));
  check = vi.fn((_: CheckRequest): Observable<CheckResponse> =>
    of({ isFeasible: true } as CheckResponse),
  );
}

describe('OptimiserStore', () => {
  let api: FakeApi;
  let store: OptimiserStore;

  beforeEach(() => {
    api = new FakeApi();
    TestBed.configureTestingModule({ providers: [{ provide: RecipeOptimiserApi, useValue: api }] });
    store = TestBed.inject(OptimiserStore);
  });

  it('starts empty and idle', () => {
    expect(store.referenceStatus()).toBe('idle');
    expect(store.recipes()).toEqual([]);
    expect(store.result()).toBeNull();
    expect(store.error()).toBeNull();
  });

  it('shows loading while reference data is on its way', () => {
    const pending = new Subject<never>();
    api.getRecipes.mockReturnValue(pending as never);

    store.loadReferenceData();

    expect(store.referenceStatus()).toBe('loading');
  });

  it('loads the recipes, solvers and default pantry', () => {
    store.loadReferenceData();

    expect(store.referenceStatus()).toBe('success');
    expect(store.recipes()).toEqual(recipes);
    expect(store.pantry()).toEqual({ Dough: 10, Meat: 6 });
    expect(store.solvers().map((s) => s.name)).toEqual(['branch-and-bound', 'greedy-ratio']);
    expect(store.solver()).toBe('branch-and-bound');
    expect(store.tieBreak()).toBe('fewest-leftovers');
  });

  it('loads only once', () => {
    store.loadReferenceData();
    store.loadReferenceData();

    expect(api.getRecipes).toHaveBeenCalledTimes(1);
  });

  it('reports a failure, and can try again', () => {
    api.getSolvers.mockReturnValueOnce(
      throwError(() => new ApiError('Cannot reach the server.', 0)),
    );

    store.loadReferenceData();

    expect(store.referenceStatus()).toBe('error');
    expect(store.error()?.message).toBe('Cannot reach the server.');

    store.loadReferenceData();

    expect(store.referenceStatus()).toBe('success');
    expect(store.error()).toBeNull();
  });

  it('edits the pantry without touching the default, and resets it', () => {
    store.loadReferenceData();

    store.setPantry({ Dough: 3, Meat: 0 });

    expect(store.pantry()).toEqual({ Dough: 3, Meat: 0 });
    expect(store.defaultPantry()).toEqual({ Dough: 10, Meat: 6 });

    store.resetPantry();

    expect(store.pantry()).toEqual({ Dough: 10, Meat: 6 });
  });

  it('optimises with the pantry, solver and tie-break rule chosen', () => {
    store.loadReferenceData();
    store.setPantry({ Dough: 4, Meat: 4 });
    store.selectSolver('greedy-ratio');
    store.selectTieBreak('most-variety');

    store.optimise();

    expect(api.optimise).toHaveBeenCalledWith({
      pantry: { Dough: 4, Meat: 4 },
      solver: 'greedy-ratio',
      tieBreak: 'most-variety',
    });
    expect(store.optimisationStatus()).toBe('success');
    expect(store.result()).toBe(optimised);
  });

  it('uses the API defaults when nothing was chosen', () => {
    store.loadReferenceData();

    store.optimise();

    expect(api.optimise).toHaveBeenCalledWith({
      pantry: { Dough: 10, Meat: 6 },
      solver: 'branch-and-bound',
      tieBreak: 'fewest-leftovers',
    });
  });

  it('keeps the error of a failed optimisation, and lets the user dismiss it', () => {
    store.loadReferenceData();
    api.optimise.mockReturnValue(
      throwError(() => new ApiError('The problem is too large to solve.', 422)),
    );

    store.optimise();

    expect(store.optimisationStatus()).toBe('error');
    expect(store.result()).toBeNull();
    expect(store.error()?.message).toBe('The problem is too large to solve.');

    store.dismissError();

    expect(store.error()).toBeNull();
  });

  it('shows a later error even after an earlier one was dismissed', () => {
    store.loadReferenceData();
    api.optimise.mockReturnValue(throwError(() => new ApiError('First.', 422)));
    store.optimise();
    store.dismissError();

    api.optimise.mockReturnValue(throwError(() => new ApiError('Second.', 422)));
    store.optimise();

    expect(store.error()?.message).toBe('Second.');
  });

  it('does not leak the details of an unexpected failure', () => {
    store.loadReferenceData();
    api.optimise.mockReturnValue(throwError(() => new TypeError('x is not a function')));

    store.optimise();

    expect(store.error()?.message).toBe('Something went wrong.');
  });

  it('checks a plan against the current pantry', () => {
    store.loadReferenceData();

    store.checkPlan({ Pie: 2 });

    expect(api.check).toHaveBeenCalledWith({ pantry: { Dough: 10, Meat: 6 }, counts: { Pie: 2 } });
    expect(store.checkStatus()).toBe('success');
    expect(store.checkResult()?.isFeasible).toBe(true);
  });

  it('forgets the check when asked', () => {
    store.loadReferenceData();
    store.checkPlan({ Pie: 2 });

    store.clearCheck();

    expect(store.checkStatus()).toBe('idle');
    expect(store.checkResult()).toBeNull();
  });

  it('reports a failed check as an error', () => {
    store.loadReferenceData();
    api.check.mockReturnValue(throwError(() => new ApiError('Unknown recipe.', 400)));

    store.checkPlan({ Nope: 1 });

    expect(store.checkStatus()).toBe('error');
    expect(store.error()?.message).toBe('Unknown recipe.');
  });

  it('plans for a set number of people with the pantry and tie-break chosen', () => {
    store.loadReferenceData();
    store.selectTieBreak('most-variety');

    store.planForPeople(7);

    expect(api.forPeople).toHaveBeenCalledWith({
      people: 7,
      pantry: { Dough: 10, Meat: 6 },
      tieBreak: 'most-variety',
    });
    expect(store.targetStatus()).toBe('success');
    expect(store.targetResult()?.peopleFed).toBe(7);
  });

  it('reports a failed plan for a set number as an error', () => {
    store.loadReferenceData();
    api.forPeople.mockReturnValue(throwError(() => new ApiError('Too large.', 422)));

    store.planForPeople(7);

    expect(store.targetStatus()).toBe('error');
    expect(store.error()?.message).toBe('Too large.');
  });
});
