/** A failed API call, in words a person can act on. */
export class ApiError extends Error {
  constructor(
    /** What to show the user. */
    override readonly message: string,
    /** The HTTP status, or 0 when the server could not be reached. */
    readonly status: number,
    /** Validation messages by field, such as `pantry.Dough`, as the API names them. */
    readonly fieldErrors: Readonly<Record<string, readonly string[]>> = {},
  ) {
    super(message);
    this.name = 'ApiError';
  }
}
