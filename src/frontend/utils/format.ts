import type { ProjectType, TaskPriority, TaskStatus } from "@/types/enums";

export const STATUS_LABELS: Record<TaskStatus, string> = {
  Backlog: "Backlog",
  ToDo: "To Do",
  InProgress: "In Progress",
  Done: "Done",
};

export const PRIORITY_LABELS: Record<TaskPriority, string> = {
  Low: "Low",
  Medium: "Medium",
  High: "High",
  Critical: "Critical",
};

export const PROJECT_TYPE_LABELS: Record<ProjectType, string> = {
  Billable: "Billable",
  NonBillable: "Non-Billable",
};

export function formatDate(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return "";
  return date.toLocaleDateString(undefined, { year: "numeric", month: "short", day: "numeric" });
}

export function formatDateTime(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return "";
  return date.toLocaleString(undefined, { dateStyle: "medium", timeStyle: "short" });
}
