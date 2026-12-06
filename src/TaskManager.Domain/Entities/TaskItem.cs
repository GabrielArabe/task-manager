using TaskManager.Domain.Enums;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Domain.Entities;

/// <summary>Named TaskItem so it does not clash with <see cref="System.Threading.Tasks.Task"/>.</summary>
public sealed class TaskItem
{
    public const int TitleMaxLength = 100;
    public const int DescriptionMaxLength = 1000;

    private TaskItem()
    {
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public TaskItemStatus Status { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public static TaskItem Create(
        Guid userId,
        string? title,
        string? description,
        TaskItemStatus status,
        DateOnly? dueDate,
        DateTime utcNow)
    {
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedAt = utcNow,
        };

        task.Update(title, description, status, dueDate, utcNow);

        return task;
    }

    public void Update(string? title, string? description, TaskItemStatus status, DateOnly? dueDate, DateTime utcNow)
    {
        var normalizedTitle = title?.Trim() ?? string.Empty;
        var normalizedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        var errors = new Dictionary<string, string[]>();

        if (normalizedTitle.Length == 0)
        {
            errors["title"] = ["Title is required."];
        }
        else if (normalizedTitle.Length > TitleMaxLength)
        {
            errors["title"] = [$"Title must be at most {TitleMaxLength} characters."];
        }

        if (normalizedDescription?.Length > DescriptionMaxLength)
        {
            errors["description"] = [$"Description must be at most {DescriptionMaxLength} characters."];
        }

        if (!Enum.IsDefined(status))
        {
            errors["status"] = ["Status is not valid."];
        }

        if (errors.Count > 0)
        {
            throw new DomainValidationException(errors);
        }

        Title = normalizedTitle;
        Description = normalizedDescription;
        Status = status;
        DueDate = dueDate;
        UpdatedAt = utcNow;
    }
}
