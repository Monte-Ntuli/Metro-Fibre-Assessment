import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** A page whose screen has not been built yet. */
@Component({
  selector: 'app-page-placeholder',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section>
      <h2>{{ title() }}</h2>
      <p>{{ description() }}</p>
    </section>
  `,
})
export class PagePlaceholder {
  readonly title = input.required<string>();
  readonly description = input('This screen is coming in a later increment.');
}
