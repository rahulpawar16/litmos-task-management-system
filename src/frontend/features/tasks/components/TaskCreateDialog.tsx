"use client";

import { ErrorMessage } from "@/components/common/ErrorMessage";
import { Modal } from "@/components/common/Modal";
import { Spinner } from "@/components/common/Spinner";
import { useCurrentUser } from "@/features/auth/hooks/useCurrentUser";
import { taskService } from "@/services/taskService";
import type { TaskInput, UserLookupItem } from "@/types/api";
import { TaskForm } from "./TaskForm";

interface TaskCreateDialogProps {
  open: boolean;
  assignees: UserLookupItem[] | undefined;
  assigneesLoading: boolean;
  assigneesError: string | null;
  onRetryAssignees: () => void;
  onClose: () => void;
  onCreated: () => void;
}

export function TaskCreateDialog({
  open,
  assignees,
  assigneesLoading,
  assigneesError,
  onRetryAssignees,
  onClose,
  onCreated,
}: TaskCreateDialogProps) {
  const user = useCurrentUser();

  async function create(input: TaskInput) {
    await taskService.create(input);
    onCreated();
  }

  return (
    <Modal open={open} title="New task" onClose={onClose}>
      {assigneesLoading ? (
        <Spinner label="Loading assignees…" />
      ) : assigneesError || !assignees ? (
        <ErrorMessage
          message={assigneesError ?? "Could not load assignees."}
          onRetry={onRetryAssignees}
        />
      ) : (
        <TaskForm
          assignees={assignees}
          initialValues={{ assignedToUserId: user.id }}
          submitLabel="Create task"
          onSubmit={create}
          onCancel={onClose}
        />
      )}
    </Modal>
  );
}
