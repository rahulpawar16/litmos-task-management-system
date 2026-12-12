import type { Metadata } from "next";
import Link from "next/link";
import { PageHeader } from "@/components/common/PageHeader";
import { EmptyState } from "@/components/common/EmptyState";

export const metadata: Metadata = { title: "Tasks" };

export default function TasksPage() {
  return (
    <>
      <PageHeader title="Tasks" actions={<Link href="/tasks/create">New task</Link>} />
      <EmptyState
        title="Task list coming soon"
        description="Filtering, sorting and paging are built in the tasks feature phase."
      />
    </>
  );
}
