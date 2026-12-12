"use client";

import { createContext, useContext } from "react";
import type { UserResponse } from "@/types/api";

export const CurrentUserContext = createContext<UserResponse | null>(null);

/** The signed-in user from GET /api/auth/me. Only valid inside the authenticated layout. */
export function useCurrentUser(): UserResponse {
  const user = useContext(CurrentUserContext);
  if (!user) throw new Error("useCurrentUser must be used inside CurrentUserProvider.");
  return user;
}
