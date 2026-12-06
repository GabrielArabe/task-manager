namespace TaskManager.Application.Tasks;

public interface ITaskService
{
    Task<IReadOnlyList<TaskResponse>> ListAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<TaskResponse> GetAsync(Guid userId, Guid taskId, CancellationToken cancellationToken = default);

    Task<TaskResponse> CreateAsync(Guid userId, SaveTaskRequest request, CancellationToken cancellationToken = default);

    Task<TaskResponse> UpdateAsync(Guid userId, Guid taskId, SaveTaskRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid userId, Guid taskId, CancellationToken cancellationToken = default);
}
