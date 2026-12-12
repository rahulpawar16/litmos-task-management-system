import { NextResponse } from "next/server";
import type { LoginResponse } from "@/types/api";
import { callBackend, csrfViolation, passThrough, setSessionCookie } from "../../_lib/bff";

export async function POST(request: Request) {
  const blocked = csrfViolation(request);
  if (blocked) return blocked;

  const upstream = await callBackend("/api/auth/login", {
    method: "POST",
    headers: { "Content-Type": "application/json", Accept: "application/json" },
    body: await request.text(),
  });
  if (!upstream.ok) return upstream instanceof NextResponse ? upstream : passThrough(upstream);

  const login = (await upstream.json()) as LoginResponse;
  const secondsLeft = Math.floor((Date.parse(login.expiresAtUtc) - Date.now()) / 1000);
  // The token stays server-side: it is only ever sent to the browser as an HttpOnly cookie.
  const response = NextResponse.json({ user: login.user });
  setSessionCookie(response, login.accessToken, Math.max(secondsLeft, 1));
  return response;
}
