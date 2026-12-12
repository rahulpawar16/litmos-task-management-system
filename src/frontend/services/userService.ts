import type { CreateUserRequest, UserLookupItem, UserResponse } from "@/types/api";
import { apiRequest } from "./apiClient";

export const userService = {
  create: (request: CreateUserRequest) =>
    apiRequest<UserResponse>("/api/users", { method: "POST", body: request }),
  // Fresh on every call (the BFF and browser never cache), so newly added users appear immediately.
  lookup: (signal?: AbortSignal) => apiRequest<UserLookupItem[]>("/api/users/lookup", { signal }),
};
