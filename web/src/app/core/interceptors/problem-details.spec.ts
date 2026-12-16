import { HttpErrorResponse } from '@angular/common/http';
import { toApiError } from './problem-details';

const failure = (status: number, error: unknown = null) => new HttpErrorResponse({ status, error });

describe('toApiError', () => {
  it('says the server cannot be reached when there is no response', () => {
    const error = toApiError(failure(0));

    expect(error.status).toBe(0);
    expect(error.message).toContain('Cannot reach the server');
  });

  it('keeps field errors from a validation problem', () => {
    const error = toApiError(
      failure(400, {
        title: 'One or more validation errors occurred.',
        status: 400,
        errors: { 'pantry.Dough': ['The quantity cannot be negative.'] },
      }),
    );

    expect(error.message).toBe('Some of the values are not valid. Check the highlighted fields.');
    expect(error.fieldErrors).toEqual({ 'pantry.Dough': ['The quantity cannot be negative.'] });
  });

  it('uses the detail of a 400 that has no field errors', () => {
    expect(toApiError(failure(400, { detail: 'The request could not be read.' })).message).toBe(
      'The request could not be read.',
    );
    expect(toApiError(failure(400)).message).toBe('The request was not valid.');
  });

  it('explains why a problem is too large to solve', () => {
    const error = toApiError(
      failure(422, {
        title: 'The problem is too large to solve.',
        detail: 'Solving took longer than 10 seconds.',
      }),
    );

    expect(error.message).toBe(
      'The problem is too large to solve. Solving took longer than 10 seconds.',
    );
  });

  it('keeps server errors vague and free of internal detail', () => {
    const error = toApiError(failure(500, { detail: 'NullReferenceException at Foo.Bar()' }));

    expect(error.message).toBe('Something went wrong on the server. Please try again in a moment.');
    expect(error.message).not.toContain('NullReference');
  });

  it('handles other statuses and bodies that are not problem details', () => {
    expect(toApiError(failure(404)).message).toBe('That could not be found.');
    expect(toApiError(failure(415, '<html>nope</html>')).message).toBe(
      'The request could not be completed (error 415).',
    );
    expect(toApiError(failure(400, { errors: 'not an object of arrays' })).message).toBe(
      'The request was not valid.',
    );
  });

  it('ignores field errors that are not lists of messages', () => {
    const error = toApiError(
      new HttpErrorResponse({ status: 400, error: { errors: { solver: 'not a list' } } }),
    );

    expect(error.fieldErrors).toEqual({});
    expect(error.message).toBe('The request was not valid.');
  });

  it('says nothing could be found for a 404', () => {
    expect(toApiError(new HttpErrorResponse({ status: 404 })).message).toBe(
      'That could not be found.',
    );
  });

  it('falls back to a general message for a 422 with no explanation', () => {
    expect(toApiError(new HttpErrorResponse({ status: 422, error: {} })).message).toBe(
      'The problem could not be solved.',
    );
  });
});
