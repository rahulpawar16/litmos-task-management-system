import type { Metadata } from "next";
import { PageHeader } from "@/components/common/PageHeader";
import { EmptyState } from "@/components/common/EmptyState";

export const metadata: Metadata = { title: "Edit task" };

export default async function EditTaskPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;

  return (
    <>
      <PageHeader title={`Edit task #${id}`} />
      <EmptyState
        title="Edit form coming soon"
        description="The edit form is built in the tasks feature phase."
      />
    </>
  );
}
