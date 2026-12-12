"use client";

import { useState } from "react";
import { ConfirmDialog } from "@/components/common/ConfirmDialog";
import { ErrorMessage } from "@/components/common/ErrorMessage";
import { ApiError } from "@/services/errors";
import { taskService } from "@/services/taskService";
import type { TaskResponse } from "@/types/api";
import { formatDate } from "@/utils/format";
import { PriorityBadge } from "./PriorityBadge";
import { ProjectTypeBadge } from "./ProjectTypeBadge";
import { StatusBadge } from "./StatusBadge";
import { TaskActionsMenu } from "./TaskActionsMenu";
import { TaskDetailDialog } from "./TaskDetailDialog";

interface TaskTableProps {
  tasks: TaskResponse[];
  caption: string;
  onDeleted: () => void;
}

const headCell = "px-4 py-3 text-left text-xs font-semibold uppercase tracking-wide text-slate-500";

export function TaskTable({ tasks, caption, onDeleted }: TaskTableProps) {
  const [selected, setSelected] = useState<TaskResponse | null>(null);
  const [toDelete, setToDelete] = useState<TaskResponse | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function confirmDelete() {
    if (!toDelete) return;
    setDeleting(true);
    setError(null);
    try {
      await taskService.remove(toDelete.id);
      setToDelete(null);
      onDeleted();
    } catch (cause) {
      setToDelete(null);
      setError(cause instanceof ApiError ? cause.message : "Could not delete the task.");
    } finally {
      setDeleting(false);
    }
  }

  return (
    <>
      {error ? (
        <div className="mb-4">
          <ErrorMessage message={error} />
        </div>
      ) : null}
      <div className="overflow-x-auto rounded-xl border border-slate-200 bg-white shadow-sm">
        <table className="w-full min-w-[48rem] border-collapse">
          <caption className="visually-hidden">{caption}</caption>
          <thead className="border-b border-slate-200 bg-slate-50">
            <tr>
              <th scope="col" className={headCell}>
                Title
              </th>
              <th scope="col" className={headCell}>
                Status
              </th>
              <th scope="col" className={headCell}>
                Priority
              </th>
              <th scope="col" className={headCell}>
                Type
              </th>
              <th scope="col" className={headCell}>
                Assignee
              </th>
              <th scope="col" className={headCell}>
                Created
              </th>
              <th scope="col" className={`${headCell} text-right`}>
                Action
              </th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {tasks.map((task) => (
              <tr key={task.id} className="hover:bg-slate-50">
                <td className="px-4 py-3">
                  <button
                    type="button"
                    onClick={() => setSelected(task)}
                    className="cursor-pointer text-left font-semibold text-blue-700 hover:underline"
                  >
                    {task.title}
                  </button>
                </td>
                <td className="px-4 py-3">
                  <StatusBadge status={task.status} />
                </td>
                <td className="px-4 py-3">
                  <PriorityBadge priority={task.priority} />
                </td>
                <td className="px-4 py-3">
                  <ProjectTypeBadge projectType={task.projectType} />
                </td>
                <td className="px-4 py-3 text-sm text-slate-700">{task.assignedTo.fullName}</td>
                <td className="whitespace-nowrap px-4 py-3 text-sm text-slate-700">
                  {formatDate(task.createdDate)}
                </td>
                <td className="px-4 py-3 text-right">
                  <TaskActionsMenu
                    taskId={task.id}
                    taskTitle={task.title}
                    canEdit={task.permissions.canEdit}
                    canDelete={task.permissions.canDelete}
                    onDelete={() => setToDelete(task)}
                  />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <TaskDetailDialog task={selected} onClose={() => setSelected(null)} />
      <ConfirmDialog
        open={toDelete !== null}
        title="Delete this task?"
        message={`"${toDelete?.title ?? ""}" will be removed from all lists. This cannot be undone from the app.`}
        confirmLabel="Delete task"
        pending={deleting}
        onConfirm={confirmDelete}
        onCancel={() => setToDelete(null)}
      />
    </>
  );
}
