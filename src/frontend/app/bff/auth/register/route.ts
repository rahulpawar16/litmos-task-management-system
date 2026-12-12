import { NextResponse } from "next/server";
import { callBackend, csrfViolation, passThrough } from "../../_lib/bff";

// Registration is anonymous, so it cannot go through the cookie-requiring generic proxy.
export async function POST(request: Request) {
  const blocked = csrfViolation(request);
  if (blocked) return blocked;

  const upstream = await callBackend("/api/auth/register", {
    method: "POST",
    headers: { "Content-Type": "application/json", Accept: "application/json" },
    body: await request.text(),
  });
  return upstream instanceof NextResponse ? upstream : passThrough(upstream);
}
