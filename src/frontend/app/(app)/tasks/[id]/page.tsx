import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { TaskDetailView } from "@/features/tasks/components/TaskDetailView";

export const metadata: Metadata = { title: "Task details" };

export default async function TaskDetailPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  const taskId = Number(id);
  if (!Number.isInteger(taskId) || taskId <= 0) notFound();
  return <TaskDetailView id={taskId} />;
}
