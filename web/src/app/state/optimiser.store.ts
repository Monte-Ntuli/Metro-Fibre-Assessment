import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, forkJoin } from 'rxjs';
import { RecipeOptimiserApi } from '../core/api/recipe-optimiser-api';
import { ApiError } from '../core/models/api-error';
import {
  CheckResponse,
  OptimiseResponse,
  PantryResponse,
  Quantities,
  Recipe,
  SolversResponse,
  TargetResponse,
} from '../core/models/api.models';

export type LoadStatus = 'idle' | 'loading' | 'success' | 'error';

/** Something fetched from the API: where it is up to, and what came back. */
export interface Remote<T> {
  readonly status: LoadStatus;
  readonly data: T | null;
  readonly error: ApiError | null;
}

interface ReferenceData {
  recipes: Recipe[];
  defaultPantry: Quantities;
  solvers: SolversResponse;
}

const idle = <T>(): Remote<T> => ({ status: 'idle', data: null, error: null });

/**
 * The one place the app's state lives. Screens read its signals and call its methods; they never
 * call the API themselves.
 *
 * Plain signals were chosen over NgRx: the state is small, each piece is a single request that is
 * loading, done or failed, and there are no cross-cutting effects that would justify actions,
 * reducers and effects. If the state grows, the signals can move behind a store without changing
 * the screens that read them.
 */
@Injectable({ providedIn: 'root' })
export class OptimiserStore {
  private readonly api = inject(RecipeOptimiserApi);

  private readonly reference = signal<Remote<ReferenceData>>(idle());
  private readonly optimisation = signal<Remote<OptimiseResponse>>(idle());
  private readonly targeting = signal<Remote<TargetResponse>>(idle());
  private readonly checking = signal<Remote<CheckResponse>>(idle());
  private readonly pantryState = signal<Quantities>({});
  private readonly solverState = signal<string | null>(null);
  private readonly tieBreakState = signal<string | null>(null);
  private readonly dismissedError = signal<ApiError | null>(null);

  /** The recipes, solvers and default pantry from the API. */
  readonly referenceStatus = computed(() => this.reference().status);
  readonly recipes = computed(() => this.reference().data?.recipes ?? []);
  readonly defaultPantry = computed(() => this.reference().data?.defaultPantry ?? {});
  readonly solvers = computed(() => this.reference().data?.solvers.solvers ?? []);
  readonly tieBreakRules = computed(() => this.reference().data?.solvers.tieBreakRules ?? []);

  /** The pantry being edited, which starts as the default. */
  readonly pantry = this.pantryState.asReadonly();

  /** The chosen solver and tie-break rule, falling back to the API's defaults. */
  readonly solver = computed(
    () => this.solverState() ?? this.reference().data?.solvers.defaultSolver ?? null,
  );
  readonly tieBreak = computed(
    () => this.tieBreakState() ?? this.reference().data?.solvers.defaultTieBreak ?? null,
  );

  /** The latest optimisation. */
  readonly optimisationStatus = computed(() => this.optimisation().status);
  readonly result = computed(() => this.optimisation().data);

  /** The latest plan for a set number of people. */
  readonly targetStatus = computed(() => this.targeting().status);
  readonly targetResult = computed(() => this.targeting().data);

  /** The latest check of a hand-built plan. */
  readonly checkStatus = computed(() => this.checking().status);
  readonly checkResult = computed(() => this.checking().data);

  /** The error to show, until the user dismisses it or a new request starts. */
  readonly error = computed(() => {
    const failed =
      this.reference().error ??
      this.optimisation().error ??
      this.targeting().error ??
      this.checking().error;
    return failed !== null && failed !== this.dismissedError() ? failed : null;
  });

  /** Loads the recipes, solvers and default pantry once. Calling it again retries only after a failure. */
  loadReferenceData(): void {
    if (this.reference().status === 'loading' || this.reference().status === 'success') {
      return;
    }

    this.run(
      forkJoin({
        recipes: this.api.getRecipes(),
        pantry: this.api.getPantry(),
        solvers: this.api.getSolvers(),
      }),
      this.reference,
      ({
        recipes,
        pantry,
        solvers,
      }: {
        recipes: Recipe[];
        pantry: PantryResponse;
        solvers: SolversResponse;
      }) => {
        this.pantryState.set({ ...pantry.pantry });
        return { recipes, defaultPantry: pantry.pantry, solvers };
      },
    );
  }

  setPantry(pantry: Quantities): void {
    this.pantryState.set({ ...pantry });
  }

  /** Puts the pantry back to the default stock. */
  resetPantry(): void {
    this.pantryState.set({ ...this.defaultPantry() });
  }

  selectSolver(name: string): void {
    this.solverState.set(name);
  }

  selectTieBreak(name: string): void {
    this.tieBreakState.set(name);
  }

  /** Solves with the current pantry, solver and tie-break rule. */
  optimise(): void {
    const solver = this.solver();
    const tieBreak = this.tieBreak();

    this.run(
      this.api.optimise({
        pantry: this.pantry(),
        ...(solver && { solver }),
        ...(tieBreak && { tieBreak }),
      }),
      this.optimisation,
      (response) => response,
    );
  }

  /** Finds the plan that feeds exactly this many people from the current pantry. */
  planForPeople(people: number): void {
    const tieBreak = this.tieBreak();

    this.run(
      this.api.forPeople({ people, pantry: this.pantry(), ...(tieBreak && { tieBreak }) }),
      this.targeting,
      (response) => response,
    );
  }

  /** Checks whether the pantry has enough to cook the given number of each recipe. */
  checkPlan(counts: Quantities): void {
    this.run(
      this.api.check({ pantry: this.pantry(), counts }),
      this.checking,
      (response) => response,
    );
  }

  /** Forgets the last check, for when the plan it was about has changed. */
  clearCheck(): void {
    this.checking.set(idle());
  }

  /** Hides the current error. */
  dismissError(): void {
    this.dismissedError.set(this.error());
  }

  private run<S, T>(
    source: Observable<S>,
    target: { set(value: Remote<T>): void },
    map: (value: S) => T,
  ): void {
    target.set({ status: 'loading', data: null, error: null });

    source.subscribe({
      next: (value) => target.set({ status: 'success', data: map(value), error: null }),
      error: (error: unknown) =>
        target.set({
          status: 'error',
          data: null,
          error: error instanceof ApiError ? error : new ApiError('Something went wrong.', 0),
        }),
    });
  }
}
