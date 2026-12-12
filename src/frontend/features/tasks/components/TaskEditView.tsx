"use client";

import { useRouter } from "next/navigation";
import { ErrorMessage } from "@/components/common/ErrorMessage";
import { PageHeader } from "@/components/common/PageHeader";
import { Spinner } from "@/components/common/Spinner";
import { taskService } from "@/services/taskService";
import type { TaskInput } from "@/types/api";
import { useAssignees } from "../hooks/useAssignees";
import { useTask } from "../hooks/useTask";
import { TaskForm } from "./TaskForm";

export function TaskEditView({ id }: { id: number }) {
  const router = useRouter();
  const task = useTask(id);
  const assignees = useAssignees();

  async function save(input: TaskInput) {
    await taskService.update(id, input);
    router.replace(`/tasks/${id}`);
  }

  const failure = task.error ?? assignees.error;
  if (task.isLoading || assignees.isLoading) return <Spinner label="Loading task…" />;
  if (failure || !task.data || !assignees.data) {
    const notFound = failure?.status === 404;
    return (
      <ErrorMessage
        message={
          notFound
            ? "This task does not exist or was deleted."
            : (failure?.message ?? "Could not load the task.")
        }
        onRetry={
          notFound
            ? undefined
            : () => {
                task.reload();
                assignees.reload();
              }
        }
      />
    );
  }

  // A user without edit permission gets the API's 403 on save; the form is simply not offered here.
  if (!task.data.permissions.canEdit) {
    return <ErrorMessage message="You do not have permission to edit this task." />;
  }

  return (
    <>
      <PageHeader title="Edit task" />
      <TaskForm
        assignees={assignees.data}
        initialValues={{
          title: task.data.title,
          description: task.data.description,
          status: task.data.status,
          priority: task.data.priority,
          assignedToUserId: task.data.assignedTo.id,
        }}
        submitLabel="Save changes"
        onSubmit={save}
        onCancel={() => router.push(`/tasks/${id}`)}
      />
    </>
  );
}
