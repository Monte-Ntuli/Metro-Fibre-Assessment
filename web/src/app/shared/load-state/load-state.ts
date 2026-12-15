import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { LoadStatus } from '../../state/optimiser.store';

/**
 * Shows what a screen needs while its data is on the way: a loading note, or a failure with a
 * retry button. Once the data has loaded, it shows the screen's own content.
 */
@Component({
  selector: 'app-load-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @switch (status()) {
      @case ('success') {
        <ng-content />
      }
      @case ('error') {
        <div class="state" role="status">
          <p>{{ failedMessage() }}</p>
          <button type="button" (click)="retry.emit()">Try again</button>
        </div>
      }
      @default {
        <p class="state" role="status">Loading…</p>
      }
    }
  `,
  styles: `
    .state {
      padding: 1rem;
      color: var(--muted);
    }
  `,
})
export class LoadState {
  readonly status = input.required<LoadStatus>();
  readonly failedMessage = input('This could not be loaded.');
  readonly retry = output<void>();
}
