import { HttpErrorResponse } from '@angular/common/http';
import { ApiError } from '../models/api-error';

/** The parts of an RFC 9457 problem details body that this app uses. */
interface ProblemDetails {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

/** Turns a failed HTTP response into an {@link ApiError} with a user-friendly message. */
export function toApiError(response: HttpErrorResponse): ApiError {
  const problem = readProblem(response.error);
  const fieldErrors = problem?.errors ?? {};

  return new ApiError(
    messageFor(response.status, problem, fieldErrors),
    response.status,
    fieldErrors,
  );
}

function messageFor(
  status: number,
  problem: ProblemDetails | undefined,
  fieldErrors: Record<string, string[]>,
): string {
  if (status === 0) {
    return 'Cannot reach the server. Check that the API is running and try again.';
  }

  if (status === 400) {
    return Object.keys(fieldErrors).length > 0
      ? 'Some of the values are not valid. Check the highlighted fields.'
      : (problem?.detail ?? 'The request was not valid.');
  }

  if (status === 422) {
    // The API explains what made the problem too big to solve.
    return (
      [problem?.title, problem?.detail].filter(Boolean).join(' ') ||
      'The problem could not be solved.'
    );
  }

  if (status === 404) {
    return 'That could not be found.';
  }

  if (status >= 500) {
    return 'Something went wrong on the server. Please try again in a moment.';
  }

  return `The request could not be completed (error ${status}).`;
}

function readProblem(body: unknown): ProblemDetails | undefined {
  if (typeof body !== 'object' || body === null) {
    return undefined;
  }

  const { title, detail, errors } = body as Record<string, unknown>;

  return {
    title: typeof title === 'string' ? title : undefined,
    detail: typeof detail === 'string' ? detail : undefined,
    errors: isFieldErrors(errors) ? errors : undefined,
  };
}

function isFieldErrors(value: unknown): value is Record<string, string[]> {
  return (
    typeof value === 'object' &&
    value !== null &&
    Object.values(value).every(
      (messages) => Array.isArray(messages) && messages.every((m) => typeof m === 'string'),
    )
  );
}
