import { Badge } from "@/components/common/Badge";
import type { ProjectType } from "@/types/enums";
import { PROJECT_TYPE_LABELS } from "@/utils/format";

export function ProjectTypeBadge({ projectType }: { projectType: ProjectType }) {
  return (
    <Badge
      label={PROJECT_TYPE_LABELS[projectType]}
      tone={projectType === "Billable" ? "success" : "neutral"}
    />
  );
}
