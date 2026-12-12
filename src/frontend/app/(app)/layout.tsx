import type { ReactNode } from "react";
import { AuthenticatedShell } from "@/features/auth/components/AuthenticatedShell";
import { CurrentUserProvider } from "@/features/auth/components/CurrentUserProvider";

// Authenticated area. proxy.ts gates by cookie presence; the API is the real authority.
export default function AppLayout({ children }: { children: ReactNode }) {
  return (
    <CurrentUserProvider>
      <AuthenticatedShell>{children}</AuthenticatedShell>
    </CurrentUserProvider>
  );
}
