import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

/** Shows a message the user needs to see, with a way to dismiss it. */
@Component({
  selector: 'app-error-banner',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="banner" role="alert">
      <p>{{ message() }}</p>
      <button type="button" (click)="dismissed.emit()">Dismiss</button>
    </div>
  `,
  styleUrl: './error-banner.scss',
})
export class ErrorBanner {
  readonly message = input.required<string>();
  readonly dismissed = output<void>();
}
