import { FormControl } from '@angular/forms';
import { MAX_QUANTITY, stockQuantity, stockQuantityMessage } from './stock-quantity';

function messageFor(value: number | null): string | null {
  return stockQuantityMessage(new FormControl(value, stockQuantity).errors);
}

describe('stock quantity rules', () => {
  it.each([0, 1, 10, MAX_QUANTITY])('accepts %s', (value) => {
    expect(messageFor(value)).toBeNull();
  });

  it('asks for a number when the field is empty', () => {
    expect(messageFor(null)).toBe('Enter a number.');
  });

  it('rejects fractions', () => {
    expect(messageFor(1.5)).toBe('Use a whole number.');
  });

  it('rejects negatives', () => {
    expect(messageFor(-1)).toBe('Cannot be negative.');
  });

  it('rejects more than the API allows', () => {
    expect(messageFor(MAX_QUANTITY + 1)).toBe('Cannot be more than 1,000,000.');
  });

  it('has a general message for a rule it does not know', () => {
    expect(stockQuantityMessage({ other: true })).toBe('Not a valid quantity.');
  });

  it('has no message when there are no errors', () => {
    expect(stockQuantityMessage(null)).toBeNull();
  });
});
