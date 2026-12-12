"use client";

import { useAsync } from "@/hooks/useAsync";
import { taskService } from "@/services/taskService";

export function useSummary() {
  return useAsync((signal) => taskService.getSummary(signal), "summary");
}
