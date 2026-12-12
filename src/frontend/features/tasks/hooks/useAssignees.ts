"use client";

import { useAsync } from "@/hooks/useAsync";
import { userService } from "@/services/userService";

/** Active users for assignee pickers/filters (GET /api/users/lookup). */
export function useAssignees() {
  return useAsync((signal) => userService.lookup(signal), "assignees");
}
