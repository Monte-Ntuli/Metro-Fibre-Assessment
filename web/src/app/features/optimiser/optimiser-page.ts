import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { LoadState } from '../../shared/load-state/load-state';
import { OptimiserStore } from '../../state/optimiser.store';
import { ResultView } from './result-view';

/** Picks a solver and tie-break rule, solves with the saved pantry, and shows the result. */
@Component({
  selector: 'app-optimiser-page',
  imports: [LoadState, ResultView],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './optimiser-page.html',
  styleUrl: './optimiser-page.scss',
})
export class OptimiserPage {
  protected readonly store = inject(OptimiserStore);

  protected readonly solving = computed(() => this.store.optimisationStatus() === 'loading');

  /** Whether the chosen solver is one that finds every best plan, so the tie-break matters. */
  protected readonly tieBreakApplies = computed(
    () => this.store.solvers().find((s) => s.name === this.store.solver())?.isExact ?? true,
  );

  protected pickSolver(event: Event): void {
    this.store.selectSolver((event.target as HTMLSelectElement).value);
  }

  protected pickTieBreak(event: Event): void {
    this.store.selectTieBreak((event.target as HTMLSelectElement).value);
  }
}
