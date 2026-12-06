using TaskManager.Domain.Enums;

namespace TaskManager.Application.Tasks;

public sealed record SaveTaskRequest(
    string Title,
    string? Description = null,
    TaskItemStatus Status = TaskItemStatus.Todo,
    DateOnly? DueDate = null);
