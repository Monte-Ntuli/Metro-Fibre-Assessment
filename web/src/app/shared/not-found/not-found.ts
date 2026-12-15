import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

/** Shown for any address the app does not have. */
@Component({
  selector: 'app-not-found',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section>
      <h2>Page not found</h2>
      <p>There is nothing at this address. <a routerLink="/recipes">Go to the recipes</a>.</p>
    </section>
  `,
})
export class NotFound {}
