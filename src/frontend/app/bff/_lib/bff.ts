/**
 * Server-only helpers shared by the BFF route handlers. The BFF is intentionally logic-free: it moves
 * the API-issued JWT between an HttpOnly cookie and the Authorization header and enforces CSRF checks.
 */
import { NextResponse } from "next/server";

export const SESSION_COOKIE = process.env.SESSION_COOKIE_NAME ?? "tm_session";

const SAFE_METHODS = new Set(["GET", "HEAD"]);
const isProduction = process.env.NODE_ENV === "production";

export function backendUrl(path: string): string {
  const base = (process.env.BACKEND_BASE_URL ?? "http://localhost:5080").replace(/\/+$/, "");
  return `${base}${path}`;
}

/** ProblemDetails-shaped error so the browser-side ApiError normalisation works for BFF-originated failures. */
export function problem(status: number, code: string, title: string): NextResponse {
  return NextResponse.json(
    { type: `https://httpstatuses.io/${status}`, title, status, code },
    { status, headers: { "Content-Type": "application/problem+json" } },
  );
}

/** Returns a 403 response when a state-changing request lacks the CSRF header or comes from another origin. */
export function csrfViolation(request: Request): NextResponse | null {
  if (SAFE_METHODS.has(request.method)) return null;
  if (request.headers.get("x-csrf") !== "1")
    return problem(403, "forbidden", "Missing CSRF header.");

  const source = request.headers.get("origin") ?? request.headers.get("referer");
  const host = request.headers.get("host");
  try {
    if (!source || !host || new URL(source).host !== host) {
      return problem(403, "forbidden", "Cross-origin request rejected.");
    }
  } catch {
    return problem(403, "forbidden", "Cross-origin request rejected.");
  }
  return null;
}

export function setSessionCookie(
  response: NextResponse,
  token: string,
  maxAgeSeconds: number,
): void {
  response.cookies.set(SESSION_COOKIE, token, {
    httpOnly: true,
    sameSite: "lax",
    secure: isProduction,
    path: "/",
    maxAge: maxAgeSeconds,
  });
}

export function clearSessionCookie(response: NextResponse): void {
  response.cookies.set(SESSION_COOKIE, "", {
    httpOnly: true,
    sameSite: "lax",
    secure: isProduction,
    path: "/",
    maxAge: 0,
  });
}

/** Calls the API; network failures become a 502 problem instead of an unhandled exception. */
export async function callBackend(
  path: string,
  init: RequestInit,
): Promise<Response | NextResponse> {
  try {
    return await fetch(backendUrl(path), { ...init, cache: "no-store", redirect: "manual" });
  } catch {
    return problem(502, "server_error", "The API is unreachable.");
  }
}

/** Copies status, content type and body of an upstream response (204/304 carry no body). */
export async function passThrough(upstream: Response): Promise<NextResponse> {
  const headers = new Headers();
  const contentType = upstream.headers.get("content-type");
  if (contentType) headers.set("Content-Type", contentType);
  const retryAfter = upstream.headers.get("retry-after");
  if (retryAfter) headers.set("Retry-After", retryAfter);
  const noBody = upstream.status === 204 || upstream.status === 304;
  return new NextResponse(noBody ? null : await upstream.text(), {
    status: upstream.status,
    headers,
  });
}
