"use client";

import Link from "next/link";
import { EmptyState } from "@/components/common/EmptyState";
import { ErrorMessage } from "@/components/common/ErrorMessage";
import { PageHeader } from "@/components/common/PageHeader";
import { Spinner } from "@/components/common/Spinner";
import { StatCard } from "@/components/common/StatCard";
import { useAsync } from "@/hooks/useAsync";
import { taskService } from "@/services/taskService";
import { TaskTable } from "@/features/tasks/components/TaskTable";
import { useSummary } from "../hooks/useSummary";

export function DashboardView() {
  const summary = useSummary();
  const mine = useAsync(
    (signal) =>
      taskService.list(
        { assignedToMe: true, sortBy: "createdDate", sortDir: "desc", pageSize: 5 },
        signal,
      ),
    "dashboard-mine",
  );

  return (
    <div className="space-y-8 [&>header]:mb-0">
      <PageHeader title="Dashboard" description="Task summary for the team." />
      {summary.isLoading ? (
        <Spinner label="Loading summary…" />
      ) : summary.error || !summary.data ? (
        <ErrorMessage
          message={summary.error?.message ?? "Could not load the summary."}
          onRetry={summary.reload}
        />
      ) : (
        <>
          <section
            aria-labelledby="by-status"
            className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm"
          >
            <h2
              id="by-status"
              className="mb-4 pb-2 text-sm font-semibold uppercase tracking-wide text-slate-500"
            >
              Tasks by status
            </h2>
            <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-6">
              <StatCard label="Total tasks" value={summary.data.totalActive} href="/tasks" />
              <StatCard
                label="Backlog"
                value={summary.data.byStatus.backlog}
                href="/tasks?status=Backlog"
              />
              <StatCard
                label="To Do"
                value={summary.data.byStatus.toDo}
                href="/tasks?status=ToDo"
              />
              <StatCard
                label="In Progress"
                value={summary.data.byStatus.inProgress}
                href="/tasks?status=InProgress"
              />
              <StatCard label="Done" value={summary.data.byStatus.done} href="/tasks?status=Done" />
              <StatCard
                label="Assigned to me"
                value={summary.data.assignedToMe}
                href="/tasks?assignedToMe=true"
              />
            </div>
          </section>
          <section
            aria-labelledby="by-priority"
            className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm"
          >
            <h2
              id="by-priority"
              className="mb-4 pb-2 text-sm font-semibold uppercase tracking-wide text-slate-500"
            >
              Tasks by priority
            </h2>
            <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-6">
              <StatCard
                label="Low"
                value={summary.data.byPriority.low}
                href="/tasks?priority=Low"
              />
              <StatCard
                label="Medium"
                value={summary.data.byPriority.medium}
                href="/tasks?priority=Medium"
              />
              <StatCard
                label="High"
                value={summary.data.byPriority.high}
                href="/tasks?priority=High"
              />
              <StatCard
                label="Critical"
                value={summary.data.byPriority.critical}
                href="/tasks?priority=Critical"
              />
            </div>
          </section>
          <section
            aria-labelledby="by-type"
            className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm"
          >
            <h2
              id="by-type"
              className="mb-4 pb-2 text-sm font-semibold uppercase tracking-wide text-slate-500"
            >
              Billable vs Non-Billable
            </h2>
            <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-6">
              <StatCard
                label="Billable"
                value={summary.data.byProjectType.billable}
                href="/tasks?projectType=Billable"
              />
              <StatCard
                label="Non-Billable"
                value={summary.data.byProjectType.nonBillable}
                href="/tasks?projectType=NonBillable"
              />
            </div>
          </section>
        </>
      )}
      <section aria-labelledby="my-tasks">
        <h2
          id="my-tasks"
          className="mb-4 pb-2 text-sm font-semibold uppercase tracking-wide text-slate-500"
        >
          My tasks
        </h2>
        {mine.isLoading ? (
          <Spinner label="Loading your tasks…" />
        ) : mine.error || !mine.data ? (
          <ErrorMessage
            message={mine.error?.message ?? "Could not load your tasks."}
            onRetry={mine.reload}
          />
        ) : mine.data.items.length === 0 ? (
          <EmptyState
            title="Nothing assigned to you"
            description="Tasks assigned to you will show up here."
          />
        ) : (
          <>
            <TaskTable
              tasks={mine.data.items}
              caption="My most recent tasks"
              onChanged={() => {
                mine.reload();
                summary.reload();
              }}
            />
            <p className="mt-3 text-sm font-medium">
              <Link href="/tasks?assignedToMe=true">View all my tasks</Link>
            </p>
          </>
        )}
      </section>
    </div>
  );
}
