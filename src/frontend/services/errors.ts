import type { ProblemDetails } from "@/types/api";

/** Normalised API failure. `status` 0 means the request never reached the API (network/timeout). */
export class ApiError extends Error {
  readonly status: number;
  readonly code: string;
  readonly fieldErrors: Record<string, string[]>;
  readonly traceId?: string;

  constructor(init: {
    status: number;
    code: string;
    message: string;
    fieldErrors?: Record<string, string[]>;
    traceId?: string;
  }) {
    super(init.message);
    this.name = "ApiError";
    this.status = init.status;
    this.code = init.code;
    this.fieldErrors = init.fieldErrors ?? {};
    this.traceId = init.traceId;
  }

  static fromProblem(problem: ProblemDetails | null, fallbackStatus: number): ApiError {
    return new ApiError({
      status: problem?.status ?? fallbackStatus,
      code: problem?.code ?? "unknown_error",
      message: problem?.detail ?? problem?.title ?? "The request failed.",
      fieldErrors: problem?.errors,
      traceId: problem?.traceId,
    });
  }
}
