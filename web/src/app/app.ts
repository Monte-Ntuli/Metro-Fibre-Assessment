import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { OptimiserStore } from './state/optimiser.store';
import { ErrorBanner } from './shared/error-banner/error-banner';

/** The page frame: title, navigation, error banner and the current screen. */
@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, ErrorBanner],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  protected readonly store = inject(OptimiserStore);

  protected readonly links = [
    { path: '/recipes', label: 'Recipes' },
    { path: '/pantry', label: 'Pantry' },
    { path: '/solve', label: 'Solve' },
    { path: '/plan-builder', label: 'Plan builder' },
  ];

  constructor() {
    this.store.loadReferenceData();
  }
}
