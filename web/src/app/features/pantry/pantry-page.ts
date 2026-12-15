import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { FormControl, FormRecord, ReactiveFormsModule } from '@angular/forms';
import { LoadState } from '../../shared/load-state/load-state';
import { stockQuantity, stockQuantityMessage } from '../../shared/validators/stock-quantity';
import { Quantities } from '../../core/models/api.models';
import { OptimiserStore } from '../../state/optimiser.store';

/** Edits how much of each ingredient is in stock. */
@Component({
  selector: 'app-pantry-page',
  imports: [ReactiveFormsModule, LoadState],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './pantry-page.html',
  styleUrl: './pantry-page.scss',
})
export class PantryPage {
  protected readonly store = inject(OptimiserStore);

  protected readonly form = new FormRecord<FormControl<number | null>>({});
  protected readonly ingredients = signal<string[]>([]);

  /** True briefly after a save, so the screen can confirm it. */
  protected readonly saved = signal(false);

  constructor() {
    // Fill the form once the pantry has loaded.
    effect(() => {
      if (this.store.referenceStatus() === 'success') {
        untracked(() => this.fill(this.store.pantry()));
      }
    });
  }

  /** Applies the form to the shared pantry, when every quantity is valid. */
  protected save(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      this.saved.set(false);
      return;
    }

    const pantry: Quantities = {};
    for (const [name, control] of Object.entries(this.form.controls)) {
      pantry[name] = control.value as number;
    }

    this.store.setPantry(pantry);
    this.form.markAsPristine();
    this.saved.set(true);
  }

  /** Puts the default stock back, in the form and in the shared pantry. */
  protected reset(): void {
    this.store.resetPantry();
    this.fill(this.store.pantry());
  }

  /** The message to show under a field, once the user has touched it. */
  protected messageFor(name: string): string | null {
    const control = this.form.controls[name];
    return control && (control.touched || control.dirty)
      ? stockQuantityMessage(control.errors)
      : null;
  }

  private fill(pantry: Quantities): void {
    for (const name of Object.keys(this.form.controls)) {
      this.form.removeControl(name);
    }
    for (const [name, quantity] of Object.entries(pantry)) {
      this.form.addControl(name, new FormControl<number | null>(quantity, stockQuantity));
    }
    this.ingredients.set(Object.keys(pantry));
    this.form.markAsPristine();
    this.form.markAsUntouched();
    this.saved.set(false);
  }

  protected edited(): void {
    this.saved.set(false);
  }
}
