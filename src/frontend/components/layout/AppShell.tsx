import type { ReactNode } from "react";
import Link from "next/link";
import { NavLinks } from "./NavLinks";
import styles from "./AppShell.module.css";

/** Authenticated application shell: header with navigation and a content area. */
export function AppShell({ children }: { children: ReactNode }) {
  return (
    <div className={styles.shell}>
      <header className={styles.header}>
        <Link href="/dashboard" className={styles.brand}>
          Task Management
        </Link>
        <NavLinks />
        {/* Wired to POST /bff/auth/logout in the authentication phase. */}
        <button
          type="button"
          className={styles.signOut}
          disabled
          title="Available after authentication is implemented"
        >
          Sign out
        </button>
      </header>
      <main className={styles.main}>{children}</main>
    </div>
  );
}
