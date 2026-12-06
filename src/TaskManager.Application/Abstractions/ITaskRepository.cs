using TaskManager.Domain.Entities;

namespace TaskManager.Application.Abstractions;

/// <summary>Every query is scoped to the owning user, so a task can never leak across accounts.</summary>
public interface ITaskRepository
{
    Task<IReadOnlyList<TaskItem>> ListByUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<TaskItem?> GetByIdAsync(Guid userId, Guid taskId, CancellationToken cancellationToken);

    Task AddAsync(TaskItem task, CancellationToken cancellationToken);

    Task UpdateAsync(TaskItem task, CancellationToken cancellationToken);

    Task DeleteAsync(TaskItem task, CancellationToken cancellationToken);
}
