import type { Metadata } from "next";
import { PageHeader } from "@/components/common/PageHeader";
import { EmptyState } from "@/components/common/EmptyState";

export const metadata: Metadata = { title: "New task" };

export default function CreateTaskPage() {
  return (
    <>
      <PageHeader
        title="New task"
        description="Tasks are created in the default project automatically."
      />
      <EmptyState
        title="Task form coming soon"
        description="The create form is built in the tasks feature phase."
      />
    </>
  );
}
