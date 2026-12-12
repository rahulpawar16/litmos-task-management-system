import type { TaskStatus } from "@/types/enums";
import type {
  PagedResponse,
  TaskInput,
  TaskListQuery,
  TaskResponse,
  TaskSummaryResponse,
} from "@/types/api";
import { apiRequest } from "./apiClient";

export const taskService = {
  list: (query: TaskListQuery, signal?: AbortSignal) =>
    apiRequest<PagedResponse<TaskResponse>>("/api/tasks", { query: { ...query }, signal }),
  get: (id: number, signal?: AbortSignal) =>
    apiRequest<TaskResponse>(`/api/tasks/${id}`, { signal }),
  create: (input: TaskInput) =>
    apiRequest<TaskResponse>("/api/tasks", { method: "POST", body: input }),
  update: (id: number, input: TaskInput) =>
    apiRequest<TaskResponse>(`/api/tasks/${id}`, { method: "PUT", body: input }),
  updateStatus: (id: number, status: TaskStatus) =>
    apiRequest<TaskResponse>(`/api/tasks/${id}/status`, { method: "PATCH", body: { status } }),
  remove: (id: number) => apiRequest<void>(`/api/tasks/${id}`, { method: "DELETE" }),
  getSummary: (signal?: AbortSignal) =>
    apiRequest<TaskSummaryResponse>("/api/tasks/summary", { signal }),
};
