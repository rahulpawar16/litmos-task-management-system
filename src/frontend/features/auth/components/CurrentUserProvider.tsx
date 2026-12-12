"use client";

import type { ReactNode } from "react";
import { ErrorMessage } from "@/components/common/ErrorMessage";
import { Spinner } from "@/components/common/Spinner";
import { useAsync } from "@/hooks/useAsync";
import { authService } from "@/services/authService";
import { CurrentUserContext } from "../hooks/useCurrentUser";

/** Loads GET /api/auth/me once for the authenticated area and shares it via context. */
export function CurrentUserProvider({ children }: { children: ReactNode }) {
  const { data, error, isLoading, reload } = useAsync((signal) => authService.me(signal), "me");

  if (isLoading) return <Spinner label="Loading your session…" />;
  if (error || !data) {
    return (
      <ErrorMessage message={error?.message ?? "Could not load your session."} onRetry={reload} />
    );
  }
  return <CurrentUserContext.Provider value={data}>{children}</CurrentUserContext.Provider>;
}
