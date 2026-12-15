import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { LoadState } from '../../shared/load-state/load-state';
import { OptimiserStore } from '../../state/optimiser.store';
import { MAX_QUANTITY, wholeNumber } from '../../shared/validators/stock-quantity';
import { ResultView } from './result-view';
import { TargetResultView } from './target-result-view';

/** Picks a solver and tie-break rule, solves with the saved pantry, and shows the result. */
@Component({
  selector: 'app-optimiser-page',
  imports: [ReactiveFormsModule, LoadState, ResultView, TargetResultView],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './optimiser-page.html',
  styleUrl: './optimiser-page.scss',
})
export class OptimiserPage {
  protected readonly store = inject(OptimiserStore);

  protected readonly solving = computed(() => this.store.optimisationStatus() === 'loading');

  protected readonly planning = computed(() => this.store.targetStatus() === 'loading');

  /** The number of people to feed, for the "feed a set number" form. */
  protected readonly people = new FormControl<number | null>(null, [
    Validators.required,
    wholeNumber,
    Validators.min(1),
    Validators.max(MAX_QUANTITY),
  ]);

  /** Whether the chosen solver is one that finds every best plan, so Solve uses the tie-break. */
  protected readonly tieBreakApplies = computed(
    () => this.store.solvers().find((s) => s.name === this.store.solver())?.isExact ?? true,
  );

  protected planForPeople(): void {
    this.people.markAsTouched();
    if (this.people.invalid) return;

    this.store.planForPeople(this.people.value as number);
  }

  protected peopleMessage(): string | null {
    const errors = this.people.errors;
    if (errors === null || !(this.people.touched || this.people.dirty)) return null;
    if (errors['required']) return 'Enter how many people to feed.';
    if (errors['wholeNumber']) return 'Use a whole number.';
    if (errors['min']) return 'Enter at least 1.';
    return `Cannot be more than ${MAX_QUANTITY.toLocaleString('en-US')}.`;
  }

  protected pickSolver(event: Event): void {
    this.store.selectSolver((event.target as HTMLSelectElement).value);
  }

  protected pickTieBreak(event: Event): void {
    this.store.selectTieBreak((event.target as HTMLSelectElement).value);
  }
}
