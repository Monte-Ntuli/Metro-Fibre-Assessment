import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TargetResponse } from '../../core/models/api.models';
import { describePlan } from './result-view';

/** Shows the plan found for a set number of people. It only displays; it never calls the API. */
@Component({
  selector: 'app-target-result-view',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './target-result-view.html',
  styleUrl: './result-view.scss',
})
export class TargetResultView {
  readonly result = input.required<TargetResponse>();

  protected readonly dishes = computed(() =>
    this.result().bestPlan.dishes.filter((dish) => dish.count > 0),
  );

  protected readonly otherPlans = computed(() =>
    this.result().otherPlans.map((plan) => describePlan(plan)),
  );
}
