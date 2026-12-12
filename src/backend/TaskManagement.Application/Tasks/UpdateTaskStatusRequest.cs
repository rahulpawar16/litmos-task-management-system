using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Tasks;

public sealed record UpdateTaskStatusRequest(TaskItemStatus? Status);
