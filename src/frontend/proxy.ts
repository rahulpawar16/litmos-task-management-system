import { NextResponse, type NextRequest } from "next/server";

// Next.js 16 route gate (formerly middleware.ts). Optimistic UX only: it cannot verify the JWT;
// the API remains the authority and answers 401/403.
const SESSION_COOKIE = process.env.SESSION_COOKIE_NAME ?? "tm_session";
const PUBLIC_PATHS = ["/login", "/register"];

export function proxy(request: NextRequest) {
  const { pathname, search } = request.nextUrl;
  const hasSession = request.cookies.has(SESSION_COOKIE);
  const isPublic = PUBLIC_PATHS.includes(pathname);

  if (!hasSession && !isPublic) {
    const url = request.nextUrl.clone();
    url.pathname = "/login";
    url.search = "";
    if (pathname !== "/") url.searchParams.set("returnUrl", pathname + search);
    return NextResponse.redirect(url);
  }
  if (hasSession && isPublic) {
    const url = request.nextUrl.clone();
    url.pathname = "/dashboard";
    url.search = "";
    return NextResponse.redirect(url);
  }
  return NextResponse.next();
}

export const config = {
  matcher: ["/((?!_next/|bff/|favicon.ico|.*\\.[a-zA-Z0-9]+$).*)"],
};
