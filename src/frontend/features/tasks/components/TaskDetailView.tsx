"use client";

import { useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { ConfirmDialog } from "@/components/common/ConfirmDialog";
import { ErrorMessage } from "@/components/common/ErrorMessage";
import { PageHeader } from "@/components/common/PageHeader";
import { Spinner } from "@/components/common/Spinner";
import { taskService } from "@/services/taskService";
import { ApiError } from "@/services/errors";
import type { TaskResponse } from "@/types/api";
import { TASK_STATUSES, type TaskStatus } from "@/types/enums";
import { STATUS_LABELS, formatDateTime } from "@/utils/format";
import { useTask } from "../hooks/useTask";
import { PriorityBadge } from "./PriorityBadge";
import { ProjectTypeBadge } from "./ProjectTypeBadge";
import { StatusBadge } from "./StatusBadge";
import styles from "./TaskDetailView.module.css";

export function TaskDetailView({ id }: { id: number }) {
  const router = useRouter();
  const { data, error, isLoading, reload } = useTask(id);
  const [updated, setUpdated] = useState<TaskResponse | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);

  if (isLoading) return <Spinner label="Loading task…" />;
  if (error || !data) {
    const notFound = error?.status === 404;
    return (
      <ErrorMessage
        message={
          notFound
            ? "This task does not exist or was deleted."
            : (error?.message ?? "Could not load the task.")
        }
        onRetry={notFound ? undefined : reload}
      />
    );
  }

  const task = updated?.id === data.id ? updated : data;

  async function changeStatus(status: TaskStatus) {
    setBusy(true);
    setActionError(null);
    try {
      setUpdated(await taskService.updateStatus(id, status));
    } catch (cause) {
      setActionError(cause instanceof ApiError ? cause.message : "Could not update the status.");
    } finally {
      setBusy(false);
    }
  }

  async function remove() {
    setBusy(true);
    setActionError(null);
    try {
      await taskService.remove(id);
      router.replace("/tasks");
    } catch (cause) {
      setConfirmOpen(false);
      setActionError(cause instanceof ApiError ? cause.message : "Could not delete the task.");
      setBusy(false);
    }
  }

  return (
    <>
      <PageHeader
        title={task.title}
        actions={
          <>
            {task.permissions.canEdit ? (
              <Link href={`/tasks/${task.id}/edit`} className="btn btn-secondary">
                Edit
              </Link>
            ) : null}
            {task.permissions.canDelete ? (
              <button
                type="button"
                className="btn btn-danger"
                onClick={() => setConfirmOpen(true)}
                disabled={busy}
              >
                Delete
              </button>
            ) : null}
          </>
        }
      />
      {actionError ? (
        <div className={styles.banner}>
          <ErrorMessage message={actionError} />
        </div>
      ) : null}
      <section className="card" aria-label="Task details">
        <dl className={styles.grid}>
          <dt>Status</dt>
          <dd className={styles.statusCell}>
            <StatusBadge status={task.status} />
            {task.permissions.canEdit ? (
              <>
                <label htmlFor="status-change" className="visually-hidden">
                  Change status
                </label>
                <select
                  id="status-change"
                  className={styles.select}
                  value={task.status}
                  disabled={busy}
                  onChange={(e) => changeStatus(e.target.value as TaskStatus)}
                >
                  {TASK_STATUSES.map((s) => (
                    <option key={s} value={s}>
                      {STATUS_LABELS[s]}
                    </option>
                  ))}
                </select>
              </>
            ) : null}
          </dd>
          <dt>Priority</dt>
          <dd>
            <PriorityBadge priority={task.priority} />
          </dd>
          <dt>Type</dt>
          <dd>
            <ProjectTypeBadge projectType={task.projectType} />
          </dd>
          <dt>Assignee</dt>
          <dd>{task.assignedTo.fullName}</dd>
          <dt>Created by</dt>
          <dd>{task.createdBy.fullName}</dd>
          <dt>Created</dt>
          <dd>{formatDateTime(task.createdDate)}</dd>
          <dt>Modified</dt>
          <dd>{formatDateTime(task.modifiedDate)}</dd>
          <dt>Description</dt>
          <dd className={styles.description}>{task.description || "No description."}</dd>
        </dl>
      </section>
      <p>
        <Link href="/tasks">Back to tasks</Link>
      </p>
      <ConfirmDialog
        open={confirmOpen}
        title="Delete this task?"
        message="The task will be removed from all lists. This cannot be undone from the app."
        confirmLabel="Delete task"
        pending={busy}
        onConfirm={remove}
        onCancel={() => setConfirmOpen(false)}
      />
    </>
  );
}
