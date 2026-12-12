"use client";

import Link from "next/link";
import { Modal } from "@/components/common/Modal";
import type { TaskResponse } from "@/types/api";
import { formatDate } from "@/utils/format";
import { PriorityBadge } from "./PriorityBadge";
import { ProjectTypeBadge } from "./ProjectTypeBadge";
import { StatusBadge } from "./StatusBadge";

interface TaskDetailDialogProps {
  task: TaskResponse | null;
  onClose: () => void;
}

/** Compact read-only summary opened from the list; the full page stays available by link. */
export function TaskDetailDialog({ task, onClose }: TaskDetailDialogProps) {
  return (
    <Modal open={task !== null} title={task?.title ?? "Task"} onClose={onClose}>
      {task && (
        <div className="space-y-4">
          <div className="flex flex-wrap items-center gap-2">
            <StatusBadge status={task.status} />
            <PriorityBadge priority={task.priority} />
            <ProjectTypeBadge projectType={task.projectType} />
          </div>
          <dl className="grid grid-cols-[6rem_1fr] gap-x-4 gap-y-2 text-sm">
            <dt className="text-slate-500">Assignee</dt>
            <dd className="font-medium text-slate-900">{task.assignedTo.fullName}</dd>
            <dt className="text-slate-500">Created</dt>
            <dd className="text-slate-900">{formatDate(task.createdDate)}</dd>
          </dl>
          <p className="whitespace-pre-wrap rounded-lg bg-slate-50 p-3 text-sm text-slate-700">
            {task.description || "No description."}
          </p>
          <div className="flex justify-end gap-2">
            <Link href={`/tasks/${task.id}`} className="btn btn-secondary">
              Full details
            </Link>
            <button type="button" className="btn btn-primary" onClick={onClose}>
              Close
            </button>
          </div>
        </div>
      )}
    </Modal>
  );
}
