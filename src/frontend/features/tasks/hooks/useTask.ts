"use client";

import { useAsync } from "@/hooks/useAsync";
import { taskService } from "@/services/taskService";

export function useTask(id: number) {
  return useAsync((signal) => taskService.get(id, signal), `task-${id}`);
}
