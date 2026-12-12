import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { ApiError } from "@/services/errors";
import { TaskForm } from "./TaskForm";

const assignees = [
  { id: 1, fullName: "Admin User" },
  { id: 2, fullName: "Sam Dev" },
];

describe("TaskForm", () => {
  it("shows required-field messages and does not submit an empty form", async () => {
    const onSubmit = jest.fn().mockResolvedValue(undefined);
    render(<TaskForm assignees={assignees} submitLabel="Create task" onSubmit={onSubmit} />);

    await userEvent.click(screen.getByRole("button", { name: "Create task" }));

    expect(screen.getByText("Title is required.")).toBeInTheDocument();
    expect(screen.getByText("Assignee is required.")).toBeInTheDocument();
    expect(onSubmit).not.toHaveBeenCalled();
  });

  it("submits the typed payload", async () => {
    const onSubmit = jest.fn().mockResolvedValue(undefined);
    render(
      <TaskForm
        assignees={assignees}
        initialValues={{ assignedToUserId: 1 }}
        submitLabel="Create task"
        onSubmit={onSubmit}
      />,
    );

    await userEvent.type(screen.getByLabelText("Title"), "  Prepare invoice ");
    await userEvent.selectOptions(screen.getByLabelText("Priority"), "High");
    await userEvent.selectOptions(screen.getByLabelText("Assignee"), "Sam Dev");
    await userEvent.click(screen.getByRole("button", { name: "Create task" }));

    expect(onSubmit).toHaveBeenCalledWith({
      title: "Prepare invoice",
      description: null,
      status: "ToDo",
      priority: "High",
      assignedToUserId: 2,
    });
  });

  it("renders server field errors next to the inputs and keeps the entered values", async () => {
    const onSubmit = jest.fn().mockRejectedValue(
      new ApiError({
        status: 400,
        code: "validation_failed",
        message: "One or more fields are invalid.",
        fieldErrors: { assignedToUserId: ["Assignee must be an active user."] },
      }),
    );
    render(
      <TaskForm
        assignees={assignees}
        initialValues={{ assignedToUserId: 2 }}
        submitLabel="Create task"
        onSubmit={onSubmit}
      />,
    );

    await userEvent.type(screen.getByLabelText("Title"), "Keep me");
    await userEvent.click(screen.getByRole("button", { name: "Create task" }));

    expect(await screen.findByText("Assignee must be an active user.")).toBeInTheDocument();
    expect(screen.getByLabelText("Assignee")).toHaveAccessibleDescription(
      "Assignee must be an active user.",
    );
    expect(screen.getByLabelText("Title")).toHaveValue("Keep me");
  });
});
