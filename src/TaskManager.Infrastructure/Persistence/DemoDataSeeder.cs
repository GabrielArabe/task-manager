using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Abstractions;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;

namespace TaskManager.Infrastructure.Persistence;

internal sealed class DemoDataSeeder(AppDbContext db, IPasswordHasher passwordHasher, TimeProvider timeProvider)
{
    public const string DemoEmail = "demo@taskmanager.dev";
    public const string DemoPassword = "Demo@12345";

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await db.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);

        var user = User.Create("Demo User", DemoEmail, passwordHasher.Hash(DemoPassword), now);

        db.Users.Add(user);
        db.Tasks.AddRange(
            TaskItem.Create(user.Id, "Prepare the interview presentation", "User story, architecture overview and a live demo.", TaskItemStatus.InProgress, today.AddDays(2), now),
            TaskItem.Create(user.Id, "Review open pull requests", null, TaskItemStatus.Todo, today.AddDays(1), now),
            TaskItem.Create(user.Id, "Book dentist appointment", "Overdue on purpose, to show how late tasks are highlighted.", TaskItemStatus.Todo, today.AddDays(-2), now),
            TaskItem.Create(user.Id, "Renew gym membership", null, TaskItemStatus.Done, today.AddDays(-5), now),
            TaskItem.Create(user.Id, "Read about the Dependency Rule", "No due date, so it comes after the dated tasks and before the finished ones.", TaskItemStatus.Todo, null, now));

        await db.SaveChangesAsync(cancellationToken);
    }
}
