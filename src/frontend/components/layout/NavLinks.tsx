"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import styles from "./Sidebar.module.css";

export interface NavItem {
  href: string;
  label: string;
}

interface NavLinksProps {
  links: NavItem[];
  onNavigate?: () => void;
}

export function NavLinks({ links, onNavigate }: NavLinksProps) {
  const pathname = usePathname();

  // Longest matching link wins; action links with a query string (e.g. "/tasks?new=1") are never
  // highlighted so they do not compete with the section link for the same path.
  const active = links
    .filter((l) => !l.href.includes("?"))
    .sort((a, b) => b.href.length - a.href.length)
    .find((l) => pathname === l.href || pathname.startsWith(`${l.href}/`))?.href;

  return (
    <nav aria-label="Main">
      <ul className={styles.navList}>
        {links.map((link) => (
          <li key={link.href}>
            <Link
              href={link.href}
              className={styles.navLink}
              aria-current={link.href === active ? "page" : undefined}
              onClick={onNavigate}
            >
              {link.label}
            </Link>
          </li>
        ))}
      </ul>
    </nav>
  );
}
