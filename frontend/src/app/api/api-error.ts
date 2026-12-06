import { HttpErrorResponse } from '@angular/common/http';

export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
    readonly validationErrors: string[] = [],
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

interface ProblemDetails {
  detail?: string;
  errors?: Record<string, string[]>;
}

const NO_RESPONSE_STATUS = 0;
const GENERIC_MESSAGE = 'Something went wrong. Please try again.';

export function toApiError(error: unknown): ApiError {
  if (!(error instanceof HttpErrorResponse)) {
    return new ApiError(NO_RESPONSE_STATUS, GENERIC_MESSAGE);
  }

  if (error.status === NO_RESPONSE_STATUS) {
    return new ApiError(
      NO_RESPONSE_STATUS,
      'Could not reach the server. Check your connection and try again.',
    );
  }

  const problem = readProblemDetails(error.error);
  const validationErrors = Object.values(problem.errors ?? {}).flat();
  const message =
    validationErrors.length > 0
      ? 'Please fix the following:'
      : (problem.detail ?? fallbackMessage(error.status));

  return new ApiError(error.status, message, validationErrors);
}

function readProblemDetails(body: unknown): ProblemDetails {
  return typeof body === 'object' && body !== null ? (body as ProblemDetails) : {};
}

function fallbackMessage(status: number): string {
  if (status === 401) return 'Your session has expired. Please log in again.';
  if (status === 404) return 'That item no longer exists.';
  return GENERIC_MESSAGE;
}
