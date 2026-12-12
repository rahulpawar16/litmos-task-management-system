import type { Metadata } from "next";
import { PageHeader } from "@/components/common/PageHeader";
import { EmptyState } from "@/components/common/EmptyState";

export const metadata: Metadata = { title: "Task details" };

export default async function TaskDetailPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;

  return (
    <>
      <PageHeader title={`Task #${id}`} />
      <EmptyState
        title="Task details coming soon"
        description="Details, status change and delete are built in the tasks feature phase."
      />
    </>
  );
}
