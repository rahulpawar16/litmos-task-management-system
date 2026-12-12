"use client";

import { useState, type FormEvent } from "react";
import { ErrorMessage } from "@/components/common/ErrorMessage";
import { FormField } from "@/components/forms/FormField";
import { SelectField } from "@/components/forms/SelectField";
import { TextAreaField } from "@/components/forms/TextAreaField";
import { ApiError } from "@/services/errors";
import type { TaskInput, UserLookupItem } from "@/types/api";
import { TASK_PRIORITIES, TASK_STATUSES, type TaskPriority, type TaskStatus } from "@/types/enums";
import { fieldError } from "@/utils/formErrors";
import { PRIORITY_LABELS, STATUS_LABELS } from "@/utils/format";
import { maxLength, required } from "@/utils/validation";
import styles from "./TaskForm.module.css";

export interface TaskFormProps {
  assignees: UserLookupItem[];
  initialValues?: Partial<TaskInput>;
  submitLabel: string;
  /** Should reject with ApiError on failure; its field errors are shown next to the inputs. */
  onSubmit: (input: TaskInput) => Promise<void>;
  onCancel?: () => void;
}

export function TaskForm({
  assignees,
  initialValues,
  submitLabel,
  onSubmit,
  onCancel,
}: TaskFormProps) {
  const [title, setTitle] = useState(initialValues?.title ?? "");
  const [description, setDescription] = useState(initialValues?.description ?? "");
  const [status, setStatus] = useState<TaskStatus>(initialValues?.status ?? "ToDo");
  const [priority, setPriority] = useState<TaskPriority>(initialValues?.priority ?? "Medium");
  const [assignee, setAssignee] = useState(
    initialValues?.assignedToUserId ? String(initialValues.assignedToUserId) : "",
  );
  const [clientErrors, setClientErrors] = useState<Record<string, string>>({});
  const [serverError, setServerError] = useState<ApiError | null>(null);
  const [pending, setPending] = useState(false);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    const errors: Record<string, string> = {};
    const titleError = required(title, "Title") ?? maxLength(title.trim(), 200, "Title");
    const descriptionError = maxLength(description, 4000, "Description");
    if (titleError) errors.title = titleError;
    if (descriptionError) errors.description = descriptionError;
    if (!assignee) errors.assignedToUserId = "Assignee is required.";
    setClientErrors(errors);
    if (Object.keys(errors).length > 0) return;

    setPending(true);
    setServerError(null);
    try {
      await onSubmit({
        title: title.trim(),
        description: description.trim() ? description : null,
        status,
        priority,
        assignedToUserId: Number(assignee),
      });
    } catch (cause) {
      setServerError(
        cause instanceof ApiError
          ? cause
          : new ApiError({ status: 0, code: "unknown_error", message: "Something went wrong." }),
      );
    } finally {
      setPending(false);
    }
  }

  const fe = serverError?.fieldErrors;
  const hasFieldErrors = !!fe && Object.keys(fe).length > 0;
  return (
    <form className={`card ${styles.form}`} onSubmit={handleSubmit} noValidate>
      {serverError ? (
        <div className={styles.banner}>
          <ErrorMessage
            message={
              hasFieldErrors ? "Please correct the highlighted fields." : serverError.message
            }
          />
        </div>
      ) : null}
      <FormField
        id="title"
        name="title"
        label="Title"
        maxLength={200}
        required
        value={title}
        onChange={(e) => setTitle(e.target.value)}
        error={clientErrors.title ?? fieldError(fe, "title")}
      />
      <TextAreaField
        id="description"
        name="description"
        label="Description"
        value={description}
        onChange={(e) => setDescription(e.target.value)}
        error={clientErrors.description ?? fieldError(fe, "description")}
      />
      <div className={styles.row}>
        <SelectField
          id="status"
          name="status"
          label="Status"
          value={status}
          onChange={(e) => setStatus(e.target.value as TaskStatus)}
          error={fieldError(fe, "status")}
        >
          {TASK_STATUSES.map((s) => (
            <option key={s} value={s}>
              {STATUS_LABELS[s]}
            </option>
          ))}
        </SelectField>
        <SelectField
          id="priority"
          name="priority"
          label="Priority"
          value={priority}
          onChange={(e) => setPriority(e.target.value as TaskPriority)}
          error={fieldError(fe, "priority")}
        >
          {TASK_PRIORITIES.map((p) => (
            <option key={p} value={p}>
              {PRIORITY_LABELS[p]}
            </option>
          ))}
        </SelectField>
      </div>
      <SelectField
        id="assignedToUserId"
        name="assignedToUserId"
        label="Assignee"
        value={assignee}
        onChange={(e) => setAssignee(e.target.value)}
        error={clientErrors.assignedToUserId ?? fieldError(fe, "assignedToUserId")}
      >
        <option value="">Select an assignee</option>
        {assignees.map((u) => (
          <option key={u.id} value={u.id}>
            {u.fullName}
          </option>
        ))}
      </SelectField>
      <div className={styles.actions}>
        <button type="submit" className="btn btn-primary" disabled={pending}>
          {pending ? "Saving…" : submitLabel}
        </button>
        {onCancel ? (
          <button type="button" className="btn btn-secondary" onClick={onCancel} disabled={pending}>
            Cancel
          </button>
        ) : null}
      </div>
    </form>
  );
}
