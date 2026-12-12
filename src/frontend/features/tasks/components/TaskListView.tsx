"use client";

import { useEffect, useRef, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { EmptyState } from "@/components/common/EmptyState";
import { ErrorMessage } from "@/components/common/ErrorMessage";
import { PageHeader } from "@/components/common/PageHeader";
import { Pagination } from "@/components/common/Pagination";
import { Spinner } from "@/components/common/Spinner";
import type { TaskListQuery } from "@/types/api";
import { useAssignees } from "../hooks/useAssignees";
import { useTasks } from "../hooks/useTasks";
import { parseTaskQuery, toSearchString } from "../taskQuery";
import styles from "./TaskListView.module.css";
import { TaskCreateDialog } from "./TaskCreateDialog";
import { TaskFilters } from "./TaskFilters";
import { TaskTable } from "./TaskTable";

export function TaskListView() {
  const router = useRouter();
  const pathname = usePathname();
  const searchParams = useSearchParams();
  const query = parseTaskQuery(new URLSearchParams(searchParams.toString()));
  const [titleFilter, setTitleFilter] = useState("");
  const filtersRef = useRef<HTMLDivElement>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const tasks = useTasks(query);
  const assignees = useAssignees();

  // URL is the single source of truth for filter/sort/paging state.
  function update(patch: Partial<TaskListQuery>, keepPage = false) {
    const next = { ...query, ...patch, page: keepPage ? patch.page : 1 };
    // Choosing an assignee replaces the "assigned to me" shortcut (the API rejects both together).
    if (patch.assignedToUserId !== undefined) next.assignedToMe = undefined;
    router.replace(`${pathname}?${toSearchString(next)}`);
  }

  // The modal's open state lives in the URL so the sidebar link (?new=1) can open it on load.
  const createOpen = searchParams.get("new") === "1";

  function setCreateOpen(open: boolean) {
    const params = new URLSearchParams(searchParams.toString());
    if (open) params.set("new", "1");
    else params.delete("new");
    const qs = params.toString();
    router.replace(qs ? `${pathname}?${qs}` : pathname);
  }

  function handleCreated() {
    setCreateOpen(false);
    setNotice("Task created.");
    tasks.reload();
  }

  // The table header sticks just below the filter bar, whose height changes as controls wrap.
  useEffect(() => {
    const el = filtersRef.current;
    if (!el) return;
    const root = document.documentElement;
    const sync = () => root.style.setProperty("--filters-h", `${el.offsetHeight}px`);
    sync();
    const observer = new ResizeObserver(sync);
    observer.observe(el);
    return () => {
      observer.disconnect();
      root.style.removeProperty("--filters-h");
    };
  }, []);

  const needle = titleFilter.trim().toLowerCase();
  const shown = tasks.data?.items.filter((t) => t.title.toLowerCase().includes(needle)) ?? [];

  return (
    <>
      <PageHeader
        title="Tasks"
        description="All tasks, filtered and sorted by the server."
        actions={
          <button type="button" className="btn btn-primary" onClick={() => setCreateOpen(true)}>
            New task
          </button>
        }
      />
      {notice && (
        <p role="status" className={styles.notice}>
          {notice}
        </p>
      )}
      <TaskCreateDialog
        open={createOpen}
        assignees={assignees.data}
        assigneesLoading={assignees.isLoading}
        assigneesError={assignees.error?.message ?? null}
        onRetryAssignees={assignees.reload}
        onClose={() => setCreateOpen(false)}
        onCreated={handleCreated}
      />
      <div ref={filtersRef} className="sticky top-0 z-20 bg-[var(--color-bg)] pb-3 pt-1">
        <TaskFilters
          query={query}
          assignees={assignees.data ?? []}
          titleFilter={titleFilter}
          onTitleFilterChange={setTitleFilter}
          onChange={(patch) => update(patch)}
        />
      </div>
      {tasks.isLoading ? (
        <Spinner label="Loading tasks…" />
      ) : tasks.error || !tasks.data ? (
        <ErrorMessage
          message={tasks.error?.message ?? "Could not load tasks."}
          onRetry={tasks.reload}
        />
      ) : tasks.data.items.length === 0 ? (
        <EmptyState
          title="No tasks found"
          description="Try changing the filters, or create a new task."
        >
          <button type="button" className="btn btn-primary" onClick={() => setCreateOpen(true)}>
            New task
          </button>
        </EmptyState>
      ) : (
        <>
          {shown.length === 0 ? (
            <EmptyState
              title="No rows match the title filter"
              description="The filter only applies to the current page."
            />
          ) : (
            <TaskTable tasks={shown} caption="Tasks" onChanged={tasks.reload} />
          )}
          <Pagination
            page={tasks.data.page}
            totalPages={tasks.data.totalPages}
            totalCount={tasks.data.totalCount}
            onPageChange={(page) => update({ page }, true)}
          />
        </>
      )}
    </>
  );
}
