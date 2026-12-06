using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Abstractions;
using TaskManager.Application.Exceptions;
using TaskManager.Domain.Entities;

namespace TaskManager.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(AppDbContext db) : IUserRepository
{
    private const int SqlServerDuplicateKeyInUniqueIndex = 2601;
    private const int SqlServerUniqueConstraintViolation = 2627;

    public Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        return db.Users.AsNoTracking().FirstOrDefaultAsync(user => user.Id == userId, cancellationToken);
    }

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
    {
        return db.Users.AsNoTracking().FirstOrDefaultAsync(user => user.Email == normalizedEmail, cancellationToken);
    }

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken)
    {
        return db.Users.AnyAsync(user => user.Email == normalizedEmail, cancellationToken);
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken)
    {
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueIndexViolation(exception))
        {
            // Two concurrent sign-ups can both pass the "email exists" check;
            // the unique index is the real guard, so surface it as the same conflict.
            db.Entry(user).State = EntityState.Detached;
            throw new EmailAlreadyRegisteredException(exception);
        }
    }

    private static bool IsUniqueIndexViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException
        {
            Number: SqlServerDuplicateKeyInUniqueIndex or SqlServerUniqueConstraintViolation,
        };
}
