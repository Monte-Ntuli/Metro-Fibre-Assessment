import { AbstractControl, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';

/** The largest quantity the API accepts for one ingredient. */
export const MAX_QUANTITY = 1_000_000;

/** Fails when a number has a fraction. An empty field is left to the `required` check. */
export const wholeNumber: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  const value: unknown = control.value;
  return typeof value === 'number' && !Number.isInteger(value) ? { wholeNumber: true } : null;
};

/** The rules for one pantry quantity, matching the backend: a whole number from 0 to 1,000,000. */
export const stockQuantity: ValidatorFn[] = [
  Validators.required,
  wholeNumber,
  Validators.min(0),
  Validators.max(MAX_QUANTITY),
];

/** A message for the first rule a control breaks, or null when it is valid. */
export function stockQuantityMessage(errors: ValidationErrors | null): string | null {
  if (errors === null) return null;
  if (errors['required']) return 'Enter a number.';
  if (errors['wholeNumber']) return 'Use a whole number.';
  if (errors['min']) return 'Cannot be negative.';
  if (errors['max']) return `Cannot be more than ${MAX_QUANTITY.toLocaleString('en-US')}.`;
  return 'Not a valid quantity.';
}
