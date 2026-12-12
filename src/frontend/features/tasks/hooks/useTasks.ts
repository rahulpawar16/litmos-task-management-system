"use client";

import { useAsync } from "@/hooks/useAsync";
import { taskService } from "@/services/taskService";
import type { TaskListQuery } from "@/types/api";

export function useTasks(query: TaskListQuery) {
  return useAsync((signal) => taskService.list(query, signal), JSON.stringify(query));
}
