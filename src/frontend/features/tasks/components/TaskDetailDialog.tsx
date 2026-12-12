"use client";

import { useState } from "react";
import { ErrorMessage } from "@/components/common/ErrorMessage";
import { Modal } from "@/components/common/Modal";
import { Spinner } from "@/components/common/Spinner";
import { taskService } from "@/services/taskService";
import type { TaskInput, TaskResponse } from "@/types/api";
import { formatDateTime } from "@/utils/format";
import { useAssignees } from "../hooks/useAssignees";
import { PriorityBadge } from "./PriorityBadge";
import { ProjectTypeBadge } from "./ProjectTypeBadge";
import { StatusBadge } from "./StatusBadge";
import { TaskForm } from "./TaskForm";

interface TaskDetailDialogProps {
  task: TaskResponse;
  startEditing?: boolean;
  onClose: () => void;
  /** Called after a successful save so the caller can reload its list. */
  onSaved: () => void;
}

/** Task details opened from the list, with in-place editing for users allowed to edit. */
export function TaskDetailDialog({
  task,
  startEditing = false,
  onClose,
  onSaved,
}: TaskDetailDialogProps) {
  const [editing, setEditing] = useState(startEditing);

  function close() {
    setEditing(false);
    onClose();
  }

  async function save(input: TaskInput) {
    await taskService.update(task.id, input);
    close();
    onSaved();
  }

  return (
    <Modal open title={editing ? "Edit task" : task.title} onClose={close}>
      {editing ? (
        <EditPanel task={task} onSubmit={save} onCancel={() => setEditing(false)} />
      ) : (
        <div className="space-y-4">
          <dl className="grid grid-cols-[7rem_1fr] items-center gap-x-4 gap-y-3 text-sm">
            <dt className="text-slate-500">Status</dt>
            <dd>
              <StatusBadge status={task.status} />
            </dd>
            <dt className="text-slate-500">Priority</dt>
            <dd>
              <PriorityBadge priority={task.priority} />
            </dd>
            <dt className="text-slate-500">Type</dt>
            <dd>
              <ProjectTypeBadge projectType={task.projectType} />
            </dd>
            <dt className="text-slate-500">Assignee</dt>
            <dd className="font-medium text-slate-900">{task.assignedTo.fullName}</dd>
            <dt className="text-slate-500">Created by</dt>
            <dd className="text-slate-900">{task.createdBy.fullName}</dd>
            <dt className="text-slate-500">Created</dt>
            <dd className="text-slate-900">{formatDateTime(task.createdDate)}</dd>
            <dt className="text-slate-500">Modified</dt>
            <dd className="text-slate-900">{formatDateTime(task.modifiedDate)}</dd>
            <dt className="self-start text-slate-500">Description</dt>
            <dd className="whitespace-pre-wrap text-slate-700">
              {task.description || "No description."}
            </dd>
          </dl>
          <div className="flex justify-end gap-2">
            <button type="button" className="btn btn-secondary" onClick={close}>
              Close
            </button>
            {task.permissions.canEdit ? (
              <button type="button" className="btn btn-primary" onClick={() => setEditing(true)}>
                Edit
              </button>
            ) : null}
          </div>
        </div>
      )}
    </Modal>
  );
}

// Separate component so assignees are only fetched once the user chooses to edit.
function EditPanel({
  task,
  onSubmit,
  onCancel,
}: {
  task: TaskResponse;
  onSubmit: (input: TaskInput) => Promise<void>;
  onCancel: () => void;
}) {
  const assignees = useAssignees();

  if (assignees.isLoading) return <Spinner label="Loading assignees…" />;
  if (assignees.error || !assignees.data) {
    return (
      <ErrorMessage
        message={assignees.error?.message ?? "Could not load assignees."}
        onRetry={assignees.reload}
      />
    );
  }

  return (
    <TaskForm
      assignees={assignees.data}
      initialValues={{
        title: task.title,
        description: task.description,
        status: task.status,
        priority: task.priority,
        assignedToUserId: task.assignedTo.id,
      }}
      submitLabel="Save changes"
      onSubmit={onSubmit}
      onCancel={onCancel}
    />
  );
}
