import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { TaskEditView } from "@/features/tasks/components/TaskEditView";

export const metadata: Metadata = { title: "Edit task" };

export default async function EditTaskPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  const taskId = Number(id);
  if (!Number.isInteger(taskId) || taskId <= 0) notFound();
  return <TaskEditView id={taskId} />;
}
