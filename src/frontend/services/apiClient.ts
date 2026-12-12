/**
 * The ONLY module that calls fetch. Everything goes through the same-origin BFF proxy (/bff/...), which
 * attaches the API bearer token from the HttpOnly session cookie. The token is never visible here.
 * Business rules do not belong in this layer: it only transports requests and normalises errors.
 */
import type { ProblemDetails } from "@/types/api";
import { ApiError } from "./errors";

/** Same-origin prefix of the BFF proxy; the browser never calls the API host directly. */
export const API_BASE = "/bff";
const REQUEST_TIMEOUT_MS = 15_000;

type QueryValue = string | number | boolean | undefined | null;

export interface RequestOptions {
  method?: "GET" | "POST" | "PUT" | "PATCH" | "DELETE";
  body?: unknown;
  query?: Record<string, QueryValue>;
  signal?: AbortSignal;
}

let redirectingToLogin = false;

function buildUrl(path: string, query?: Record<string, QueryValue>): string {
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query ?? {})) {
    if (value !== undefined && value !== null && value !== "") params.set(key, String(value));
  }
  const qs = params.toString();
  return `${API_BASE}${path}${qs ? `?${qs}` : ""}`;
}

function redirectToLogin(): void {
  if (typeof window === "undefined" || redirectingToLogin || window.location.pathname === "/login")
    return;
  redirectingToLogin = true;
  const returnUrl = encodeURIComponent(window.location.pathname + window.location.search);
  // Full navigation on purpose: it discards all client state of the expired session (this module has no router).
  // eslint-disable-next-line @next/next/no-location-assign-relative-destination
  window.location.href = `/login?returnUrl=${returnUrl}`;
}

export async function apiRequest<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const { method = "GET", body, query, signal } = options;
  const headers: Record<string, string> = { Accept: "application/json" };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  // CSRF defence for cookie auth: custom header required by the BFF on every state-changing request.
  if (method !== "GET") headers["X-CSRF"] = "1";

  const timeout = AbortSignal.timeout(REQUEST_TIMEOUT_MS);
  let response: Response;
  try {
    response = await fetch(buildUrl(path, query), {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      credentials: "same-origin",
      cache: "no-store",
      signal: signal ? AbortSignal.any([signal, timeout]) : timeout,
    });
  } catch (cause) {
    if (signal?.aborted) throw cause; // caller cancelled; not an API failure
    throw new ApiError({
      status: 0,
      code: "network_error",
      message: "Could not reach the server. Check your connection and try again.",
    });
  }

  if (response.status === 401) redirectToLogin();

  if (!response.ok) {
    const problem = (await response.json().catch(() => null)) as ProblemDetails | null;
    throw ApiError.fromProblem(problem, response.status);
  }

  if (response.status === 204) return undefined as T;
  return (await response.json()) as T;
}
