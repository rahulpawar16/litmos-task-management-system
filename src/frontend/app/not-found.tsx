import Link from "next/link";
import { EmptyState } from "@/components/common/EmptyState";

export default function NotFound() {
  return (
    <main style={{ padding: "var(--space-8)" }}>
      <EmptyState title="Page not found" description="The page you are looking for does not exist.">
        <Link href="/dashboard">Go to dashboard</Link>
      </EmptyState>
    </main>
  );
}
