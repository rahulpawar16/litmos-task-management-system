import { render, screen } from "@testing-library/react";
import { TASK_STATUSES } from "@/types/enums";
import { StatusBadge } from "./StatusBadge";

describe("StatusBadge", () => {
  it.each([
    ["Backlog", "Backlog"],
    ["ToDo", "To Do"],
    ["InProgress", "In Progress"],
    ["Done", "Done"],
  ] as const)("shows a readable text label for %s", (status, label) => {
    render(<StatusBadge status={status} />);
    expect(screen.getByText(label)).toBeInTheDocument();
  });

  it("covers every status in the contract", () => {
    expect(TASK_STATUSES).toHaveLength(4);
  });
});
