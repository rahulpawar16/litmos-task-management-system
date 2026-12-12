"use client";

import { ErrorMessage } from "@/components/common/ErrorMessage";

export default function RootError({
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  return (
    <main style={{ padding: "var(--space-8)" }}>
      <ErrorMessage message="Something went wrong. Please try again." onRetry={reset} />
    </main>
  );
}
