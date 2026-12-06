using TaskManager.Application.Abstractions;
using TaskManager.Application.Exceptions;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;

namespace TaskManager.Application.Tasks;

internal sealed class TaskService(ITaskRepository taskRepository, TimeProvider timeProvider) : ITaskService
{
    public async Task<IReadOnlyList<TaskResponse>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var tasks = await taskRepository.ListByUserAsync(userId, cancellationToken);

        return [.. InAttentionOrder(tasks).Select(TaskResponse.From)];
    }

    public async Task<TaskResponse> GetAsync(Guid userId, Guid taskId, CancellationToken cancellationToken = default)
    {
        var task = await GetOwnedTaskAsync(userId, taskId, cancellationToken);

        return TaskResponse.From(task);
    }

    public async Task<TaskResponse> CreateAsync(Guid userId, SaveTaskRequest request, CancellationToken cancellationToken = default)
    {
        var task = TaskItem.Create(userId, request.Title, request.Description, request.Status, request.DueDate, UtcNow);

        await taskRepository.AddAsync(task, cancellationToken);

        return TaskResponse.From(task);
    }

    public async Task<TaskResponse> UpdateAsync(Guid userId, Guid taskId, SaveTaskRequest request, CancellationToken cancellationToken = default)
    {
        var task = await GetOwnedTaskAsync(userId, taskId, cancellationToken);

        task.Update(request.Title, request.Description, request.Status, request.DueDate, UtcNow);
        await taskRepository.UpdateAsync(task, cancellationToken);

        return TaskResponse.From(task);
    }

    public async Task DeleteAsync(Guid userId, Guid taskId, CancellationToken cancellationToken = default)
    {
        var task = await GetOwnedTaskAsync(userId, taskId, cancellationToken);

        await taskRepository.DeleteAsync(task, cancellationToken);
    }

    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    // What needs attention comes first: open tasks by due date, then undated ones, then finished ones.
    private static IEnumerable<TaskItem> InAttentionOrder(IEnumerable<TaskItem> tasks) =>
        tasks
            .OrderBy(task => task.Status == TaskItemStatus.Done)
            .ThenBy(task => task.DueDate is null)
            .ThenBy(task => task.DueDate)
            .ThenBy(task => task.CreatedAt);

    // A task owned by someone else is reported as "not found" so its existence is not revealed.
    private async Task<TaskItem> GetOwnedTaskAsync(Guid userId, Guid taskId, CancellationToken cancellationToken) =>
        await taskRepository.GetByIdAsync(userId, taskId, cancellationToken)
        ?? throw new NotFoundException($"Task '{taskId}' was not found.");
}
