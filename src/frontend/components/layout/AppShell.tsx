import type { ReactNode } from "react";
import styles from "./AppShell.module.css";

interface AppShellProps {
  sidebar: ReactNode;
  header: ReactNode;
  children: ReactNode;
}

/** Layout frame only: sidebar column + header/content column. Collapse behaviour is handled in the Sidebar. */
export function AppShell({ sidebar, header, children }: AppShellProps) {
  return (
    <div className={styles.shell}>
      {sidebar}
      <div className={styles.column}>
        {header}
        <main className={styles.main}>{children}</main>
      </div>
    </div>
  );
}
