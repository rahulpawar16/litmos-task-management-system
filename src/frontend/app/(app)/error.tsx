"use client";

import { ErrorMessage } from "@/components/common/ErrorMessage";

export default function AppError({
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  return <ErrorMessage message="Something went wrong while loading this page." onRetry={reset} />;
}
