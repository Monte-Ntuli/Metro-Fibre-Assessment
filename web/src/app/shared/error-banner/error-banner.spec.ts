import { TestBed } from '@angular/core/testing';
import { ErrorBanner } from './error-banner';

describe('ErrorBanner', () => {
  it('announces the message and lets it be dismissed', async () => {
    const fixture = TestBed.createComponent(ErrorBanner);
    fixture.componentRef.setInput('message', 'Cannot reach the server.');
    const dismissed = vi.fn();
    fixture.componentInstance.dismissed.subscribe(dismissed);
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'Cannot reach the server.',
    );

    element.querySelector('button')!.click();
    expect(dismissed).toHaveBeenCalledOnce();
  });
});
