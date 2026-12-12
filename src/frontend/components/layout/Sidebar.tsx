import Link from "next/link";
import { NavLinks, type NavItem } from "./NavLinks";
import styles from "./Sidebar.module.css";

interface SidebarProps {
  links: NavItem[];
  open: boolean;
  onNavigate: () => void;
}

/** Fixed column on wide screens; slides over the content on narrow screens when `open`. */
export function Sidebar({ links, open, onNavigate }: SidebarProps) {
  return (
    <aside id="app-sidebar" className={`${styles.sidebar} ${open ? styles.open : ""}`}>
      <Link href="/dashboard" className={styles.brand} onClick={onNavigate}>
        Task Management
      </Link>
      <NavLinks links={links} onNavigate={onNavigate} />
    </aside>
  );
}
