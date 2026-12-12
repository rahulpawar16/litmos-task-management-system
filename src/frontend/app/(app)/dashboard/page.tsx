import type { Metadata } from "next";
import { PageHeader } from "@/components/common/PageHeader";
import { EmptyState } from "@/components/common/EmptyState";

export const metadata: Metadata = { title: "Dashboard" };

export default function DashboardPage() {
  return (
    <>
      <PageHeader title="Dashboard" description="Task summary for the team." />
      <EmptyState
        title="Dashboard coming soon"
        description="Summary tiles are built in the dashboard feature phase."
      />
    </>
  );
}
