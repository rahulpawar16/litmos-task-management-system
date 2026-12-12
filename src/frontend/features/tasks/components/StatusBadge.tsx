import { Badge, type BadgeTone } from "@/components/common/Badge";
import type { TaskStatus } from "@/types/enums";
import { STATUS_LABELS } from "@/utils/format";

const TONES: Record<TaskStatus, BadgeTone> = {
  Backlog: "neutral",
  ToDo: "info",
  InProgress: "warning",
  Done: "success",
};

export function StatusBadge({ status }: { status: TaskStatus }) {
  return <Badge label={STATUS_LABELS[status]} tone={TONES[status]} />;
}
