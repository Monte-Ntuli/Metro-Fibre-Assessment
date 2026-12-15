import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { LoadState } from '../../shared/load-state/load-state';
import { OptimiserStore } from '../../state/optimiser.store';

/** Lists the recipes the optimiser chooses from. */
@Component({
  selector: 'app-recipes-page',
  imports: [LoadState],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './recipes-page.html',
  styleUrl: './recipes-page.scss',
})
export class RecipesPage {
  protected readonly store = inject(OptimiserStore);

  /** Each recipe with its ingredients as a list, so the template stays simple. */
  protected readonly rows = computed(() =>
    this.store.recipes().map((recipe) => ({
      name: recipe.name,
      feeds: recipe.feeds,
      ingredients: Object.entries(recipe.ingredients).map(([name, quantity]) => ({
        name,
        quantity,
      })),
    })),
  );
}
