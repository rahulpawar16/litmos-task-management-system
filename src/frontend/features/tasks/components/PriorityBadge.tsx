import { Badge, type BadgeTone } from "@/components/common/Badge";
import type { TaskPriority } from "@/types/enums";
import { PRIORITY_LABELS } from "@/utils/format";

const TONES: Record<TaskPriority, BadgeTone> = {
  Low: "neutral",
  Medium: "info",
  High: "warning",
  Critical: "danger",
};

export function PriorityBadge({ priority }: { priority: TaskPriority }) {
  return <Badge label={PRIORITY_LABELS[priority]} tone={TONES[priority]} />;
}
