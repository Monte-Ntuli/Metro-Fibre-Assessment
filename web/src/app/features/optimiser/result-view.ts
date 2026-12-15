import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { OptimiseResponse, PlanCounts } from '../../core/models/api.models';

/** Shows the outcome of one optimisation. It only displays; it never calls the API. */
@Component({
  selector: 'app-result-view',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './result-view.html',
  styleUrl: './result-view.scss',
})
export class ResultView {
  readonly result = input.required<OptimiseResponse>();

  /** Dishes actually being made. */
  protected readonly dishes = computed(() =>
    this.result().bestPlan.dishes.filter((dish) => dish.count > 0),
  );

  protected readonly bindingIngredients = computed(() => new Set(this.result().bindingIngredients));

  /** The other plans that feed just as many people, as short readable lines. */
  protected readonly otherPlans = computed(() =>
    this.result()
      .optimalPlans.slice(1)
      .map((plan) => describePlan(plan)),
  );

  protected readonly solveTime = computed(() => {
    const ms = this.result().solveTimeMilliseconds;
    return ms < 1 ? '< 1 ms' : `${ms.toFixed(ms < 10 ? 1 : 0)} ms`;
  });
}

/** "Pie × 2, Sandwich × 1" for a plan's counts, leaving out recipes that are not made. */
export function describePlan(plan: PlanCounts): string {
  const parts = Object.entries(plan.counts)
    .filter(([, count]) => count > 0)
    .map(([recipe, count]) => `${recipe} × ${count}`);
  return parts.length > 0 ? parts.join(', ') : 'Nothing cooked';
}
