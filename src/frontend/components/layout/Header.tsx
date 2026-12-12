import styles from "./Header.module.css";

interface HeaderProps {
  userName: string;
  role: string;
  menuOpen: boolean;
  signingOut: boolean;
  onMenuToggle: () => void;
  onSignOut: () => void;
}

export function Header({
  userName,
  role,
  menuOpen,
  signingOut,
  onMenuToggle,
  onSignOut,
}: HeaderProps) {
  return (
    <header className={styles.header}>
      <button
        type="button"
        className={`btn btn-secondary ${styles.menu}`}
        aria-expanded={menuOpen}
        aria-controls="app-sidebar"
        onClick={onMenuToggle}
      >
        Menu
      </button>
      <div className={styles.user}>
        <span className={styles.name}>{userName}</span>
        <span className={styles.role}>{role}</span>
      </div>
      <button type="button" className="btn btn-secondary" onClick={onSignOut} disabled={signingOut}>
        {signingOut ? "Signing out…" : "Sign out"}
      </button>
    </header>
  );
}
