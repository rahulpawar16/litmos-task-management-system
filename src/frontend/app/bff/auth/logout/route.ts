import { NextResponse } from "next/server";
import { clearSessionCookie, csrfViolation } from "../../_lib/bff";

export async function POST(request: Request) {
  const blocked = csrfViolation(request);
  if (blocked) return blocked;

  const response = new NextResponse(null, { status: 204 });
  clearSessionCookie(response);
  return response;
}
