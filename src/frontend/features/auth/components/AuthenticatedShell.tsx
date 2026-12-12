"use client";

import { useState, type ReactNode } from "react";
import { useRouter } from "next/navigation";
import { AppShell } from "@/components/layout/AppShell";
import { Header } from "@/components/layout/Header";
import type { NavItem } from "@/components/layout/NavLinks";
import { Sidebar } from "@/components/layout/Sidebar";
import { authService } from "@/services/authService";
import { useCurrentUser } from "../hooks/useCurrentUser";

const BASE_LINKS: NavItem[] = [
  { href: "/dashboard", label: "Dashboard" },
  { href: "/tasks", label: "Tasks" },
];

export function AuthenticatedShell({ children }: { children: ReactNode }) {
  const user = useCurrentUser();
  const router = useRouter();
  const [menuOpen, setMenuOpen] = useState(false);
  const [signingOut, setSigningOut] = useState(false);

  // Hiding the link is cosmetic; POST /api/users is enforced by the API (403 for non-admins).
  const links =
    user.role === "Admin"
      ? [...BASE_LINKS, { href: "/users/create", label: "Add User" }]
      : BASE_LINKS;

  async function signOut() {
    setSigningOut(true);
    try {
      await authService.logout();
    } finally {
      router.replace("/login");
      router.refresh();
    }
  }

  return (
    <AppShell
      sidebar={<Sidebar links={links} open={menuOpen} onNavigate={() => setMenuOpen(false)} />}
      header={
        <Header
          userName={user.fullName}
          role={user.role}
          menuOpen={menuOpen}
          signingOut={signingOut}
          onMenuToggle={() => setMenuOpen((v) => !v)}
          onSignOut={signOut}
        />
      }
    >
      {children}
    </AppShell>
  );
}
