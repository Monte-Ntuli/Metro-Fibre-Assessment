import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { LoadStatus } from '../../state/optimiser.store';
import { LoadState } from './load-state';

@Component({
  imports: [LoadState],
  template: `
    <app-load-state
      [status]="status()"
      failedMessage="Could not load."
      (retry)="retries = retries + 1"
    >
      <p class="content">Loaded content</p>
    </app-load-state>
  `,
})
class Host {
  readonly status = signal<LoadStatus>('idle');
  retries = 0;
}

async function render(status: LoadStatus) {
  const fixture = TestBed.createComponent(Host);
  fixture.componentInstance.status.set(status);
  await fixture.whenStable();
  return { fixture, element: fixture.nativeElement as HTMLElement };
}

describe('LoadState', () => {
  it.each<LoadStatus>(['idle', 'loading'])('shows a loading note while %s', async (status) => {
    const { element } = await render(status);

    expect(element.textContent).toContain('Loading…');
    expect(element.querySelector('.content')).toBeNull();
  });

  it('shows the content once loaded', async () => {
    const { element } = await render('success');

    expect(element.querySelector('.content')?.textContent).toBe('Loaded content');
    expect(element.textContent).not.toContain('Loading…');
  });

  it('shows the failure message and asks to retry', async () => {
    const { fixture, element } = await render('error');

    expect(element.textContent).toContain('Could not load.');
    expect(element.querySelector('.content')).toBeNull();

    element.querySelector('button')!.click();
    expect(fixture.componentInstance.retries).toBe(1);
  });

  it('moves from loading to content when the status changes', async () => {
    const { fixture, element } = await render('loading');

    fixture.componentInstance.status.set('success');
    await fixture.whenStable();

    expect(element.querySelector('.content')).not.toBeNull();
  });
});
