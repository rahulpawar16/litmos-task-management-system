import styles from "./Badge.module.css";

export type BadgeTone = "neutral" | "info" | "success" | "warning" | "danger";

interface BadgeProps {
  label: string;
  tone: BadgeTone;
}

/** Text label plus colour, so meaning never relies on colour alone. */
export function Badge({ label, tone }: BadgeProps) {
  return <span className={`${styles.badge} ${styles[tone]}`}>{label}</span>;
}
