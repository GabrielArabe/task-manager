using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Domain.Tests;

public class TaskItemTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly DueDate = new(2026, 2, 1);

    [Fact]
    public void Create_WithValidData_ReturnsTaskOwnedByUser()
    {
        var task = TaskItem.Create(UserId, "  Write report  ", "  Quarterly numbers  ", TaskItemStatus.InProgress, DueDate, Now);

        Assert.NotEqual(Guid.Empty, task.Id);
        Assert.Equal(UserId, task.UserId);
        Assert.Equal("Write report", task.Title);
        Assert.Equal("Quarterly numbers", task.Description);
        Assert.Equal(TaskItemStatus.InProgress, task.Status);
        Assert.Equal(DueDate, task.DueDate);
        Assert.Equal(Now, task.CreatedAt);
        Assert.Equal(Now, task.UpdatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankTitle_Throws(string? title)
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => TaskItem.Create(UserId, title, null, TaskItemStatus.Todo, null, Now));

        Assert.Contains("title", exception.Errors.Keys);
    }

    [Fact]
    public void Create_WithTitleAtMaxLength_Succeeds()
    {
        var title = new string('a', TaskItem.TitleMaxLength);

        var task = TaskItem.Create(UserId, title, null, TaskItemStatus.Todo, null, Now);

        Assert.Equal(title, task.Title);
    }

    [Fact]
    public void Create_WithTitleOverMaxLength_Throws()
    {
        var title = new string('a', TaskItem.TitleMaxLength + 1);

        var exception = Assert.Throws<DomainValidationException>(
            () => TaskItem.Create(UserId, title, null, TaskItemStatus.Todo, null, Now));

        Assert.Contains("title", exception.Errors.Keys);
    }

    [Fact]
    public void Create_WithDescriptionAtMaxLength_Succeeds()
    {
        var description = new string('a', TaskItem.DescriptionMaxLength);

        var task = TaskItem.Create(UserId, "Title", description, TaskItemStatus.Todo, null, Now);

        Assert.Equal(description, task.Description);
    }

    [Fact]
    public void Create_WithDescriptionOverMaxLength_Throws()
    {
        var description = new string('a', TaskItem.DescriptionMaxLength + 1);

        var exception = Assert.Throws<DomainValidationException>(
            () => TaskItem.Create(UserId, "Title", description, TaskItemStatus.Todo, null, Now));

        Assert.Contains("description", exception.Errors.Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankDescription_StoresNull(string? description)
    {
        var task = TaskItem.Create(UserId, "Title", description, TaskItemStatus.Todo, null, Now);

        Assert.Null(task.Description);
    }

    [Fact]
    public void Create_WithUndefinedStatus_Throws()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => TaskItem.Create(UserId, "Title", null, (TaskItemStatus)99, null, Now));

        Assert.Contains("status", exception.Errors.Keys);
    }

    [Fact]
    public void Create_WithSeveralInvalidFields_ReportsAllOfThem()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => TaskItem.Create(UserId, "", new string('a', TaskItem.DescriptionMaxLength + 1), (TaskItemStatus)99, null, Now));

        Assert.Equal(["description", "status", "title"], exception.Errors.Keys.Order());
    }

    [Fact]
    public void Update_WithValidData_ChangesFieldsAndUpdatedAt()
    {
        var task = TaskItem.Create(UserId, "Title", "Description", TaskItemStatus.Todo, DueDate, Now);
        var later = Now.AddHours(2);

        task.Update("New title", null, TaskItemStatus.Done, null, later);

        Assert.Equal("New title", task.Title);
        Assert.Null(task.Description);
        Assert.Equal(TaskItemStatus.Done, task.Status);
        Assert.Null(task.DueDate);
        Assert.Equal(Now, task.CreatedAt);
        Assert.Equal(later, task.UpdatedAt);
    }

    [Fact]
    public void Update_WithInvalidData_ThrowsAndKeepsCurrentState()
    {
        var task = TaskItem.Create(UserId, "Title", "Description", TaskItemStatus.Todo, DueDate, Now);

        Assert.Throws<DomainValidationException>(
            () => task.Update("", "Other", TaskItemStatus.Done, null, Now.AddHours(2)));

        Assert.Equal("Title", task.Title);
        Assert.Equal("Description", task.Description);
        Assert.Equal(TaskItemStatus.Todo, task.Status);
        Assert.Equal(DueDate, task.DueDate);
        Assert.Equal(Now, task.UpdatedAt);
    }
}
