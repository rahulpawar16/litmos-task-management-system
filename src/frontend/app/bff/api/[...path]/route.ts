import { NextResponse, type NextRequest } from "next/server";
import {
  SESSION_COOKIE,
  callBackend,
  clearSessionCookie,
  csrfViolation,
  passThrough,
  problem,
} from "../../_lib/bff";

type RouteContext = { params: Promise<{ path: string[] }> };

// Only paths under /api/ are reachable: this route lives at /bff/api/* and always forwards to {API}/api/*.
async function proxy(request: NextRequest, { params }: RouteContext) {
  const { path } = await params;
  if (path.some((s) => s === "" || s === "." || s === ".." || /[\\/]/.test(s))) {
    return problem(400, "validation_failed", "Invalid path.");
  }

  const blocked = csrfViolation(request);
  if (blocked) return blocked;

  const token = request.cookies.get(SESSION_COOKIE)?.value;
  if (!token) return problem(401, "unauthorized", "Authentication required.");

  const headers: Record<string, string> = {
    Authorization: `Bearer ${token}`,
    Accept: request.headers.get("accept") ?? "application/json",
  };
  const requestId = request.headers.get("x-request-id");
  if (requestId) headers["X-Request-Id"] = requestId;

  const hasBody = request.method !== "GET" && request.method !== "HEAD";
  const body = hasBody ? await request.text() : "";
  if (body) headers["Content-Type"] = request.headers.get("content-type") ?? "application/json";

  const upstream = await callBackend(
    `/api/${path.map(encodeURIComponent).join("/")}${request.nextUrl.search}`,
    {
      method: request.method,
      headers,
      body: body || undefined,
    },
  );
  if (upstream instanceof NextResponse) return upstream;

  const response = await passThrough(upstream);
  // An expired/deactivated session: drop the cookie so the route gate sends the user to /login.
  if (upstream.status === 401) clearSessionCookie(response);
  return response;
}

export { proxy as GET, proxy as POST, proxy as PUT, proxy as PATCH, proxy as DELETE };
