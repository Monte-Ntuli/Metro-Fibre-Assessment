import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  untracked,
} from '@angular/core';
import { FormControl, FormRecord, ReactiveFormsModule } from '@angular/forms';
import { Quantities } from '../../core/models/api.models';
import { LoadState } from '../../shared/load-state/load-state';
import { stockQuantity, stockQuantityMessage } from '../../shared/validators/stock-quantity';
import { OptimiserStore } from '../../state/optimiser.store';

/** Lets the user choose how many of each dish to cook, and checks it against the pantry. */
@Component({
  selector: 'app-plan-builder-page',
  imports: [ReactiveFormsModule, LoadState],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './plan-builder-page.html',
  styleUrl: './plan-builder-page.scss',
})
export class PlanBuilderPage {
  protected readonly store = inject(OptimiserStore);

  protected readonly form = new FormRecord<FormControl<number | null>>({});

  protected readonly checking = computed(() => this.store.checkStatus() === 'loading');

  /** The best plan from the Solve screen, if one has been worked out. */
  protected readonly bestPlan = computed(
    () => this.store.result()?.optimalPlans[0]?.counts ?? null,
  );

  constructor() {
    // One field per recipe, once the recipes have loaded. Everything starts at zero.
    effect(() => {
      const recipes = this.store.recipes();
      untracked(() => {
        for (const name of Object.keys(this.form.controls)) {
          this.form.removeControl(name);
        }
        for (const recipe of recipes) {
          this.form.addControl(recipe.name, new FormControl<number | null>(0, stockQuantity));
        }
      });
    });

    // A change to the plan makes the last check out of date.
    this.form.valueChanges.subscribe(() => this.store.clearCheck());
  }

  protected check(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) return;

    const counts: Quantities = {};
    for (const [name, control] of Object.entries(this.form.controls)) {
      counts[name] = control.value as number;
    }
    this.store.checkPlan(counts);
  }

  /** Fills the form with the best plan found on the Solve screen. */
  protected useBestPlan(): void {
    const best = this.bestPlan();
    if (best === null) return;

    for (const [name, control] of Object.entries(this.form.controls)) {
      control.setValue(best[name] ?? 0);
    }
    this.form.markAsPristine();
  }

  protected clearPlan(): void {
    for (const control of Object.values(this.form.controls)) {
      control.setValue(0);
    }
  }

  protected messageFor(name: string): string | null {
    const control = this.form.controls[name];
    return control && (control.touched || control.dirty)
      ? stockQuantityMessage(control.errors)
      : null;
  }
}
