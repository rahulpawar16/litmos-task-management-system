"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import styles from "./AppShell.module.css";

// Route list only; which links a user may see is refined by role once authentication is wired (UI hint, not security).
const links = [
  { href: "/dashboard", label: "Dashboard" },
  { href: "/tasks", label: "Tasks" },
  { href: "/tasks/create", label: "New task" },
  { href: "/users/create", label: "Add user" },
] as const;

export function NavLinks() {
  const pathname = usePathname();

  // Longest matching link wins so "/tasks/create" does not also highlight "/tasks".
  const active = [...links]
    .sort((a, b) => b.href.length - a.href.length)
    .find((l) => pathname === l.href || pathname.startsWith(`${l.href}/`))?.href;

  return (
    <nav aria-label="Main" className={styles.nav}>
      <ul className={styles.navList}>
        {links.map((link) => (
          <li key={link.href}>
            <Link
              href={link.href}
              className={styles.navLink}
              aria-current={link.href === active ? "page" : undefined}
            >
              {link.label}
            </Link>
          </li>
        ))}
      </ul>
    </nav>
  );
}
