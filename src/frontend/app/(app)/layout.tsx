import type { ReactNode } from "react";
import { AppShell } from "@/components/layout/AppShell";

// Authenticated area. Session gating (proxy.ts in Next.js 16) is added in the authentication phase.
export default function AppLayout({ children }: { children: ReactNode }) {
  return <AppShell>{children}</AppShell>;
}
