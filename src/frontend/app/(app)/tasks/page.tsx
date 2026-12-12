import { Suspense } from "react";
import type { Metadata } from "next";
import { Spinner } from "@/components/common/Spinner";
import { TaskListView } from "@/features/tasks/components/TaskListView";

export const metadata: Metadata = { title: "Tasks" };

export default function TasksPage() {
  return (
    <Suspense fallback={<Spinner />}>
      <TaskListView />
    </Suspense>
  );
}
