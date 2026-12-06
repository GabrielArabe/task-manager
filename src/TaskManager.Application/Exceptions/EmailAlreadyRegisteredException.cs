namespace TaskManager.Application.Exceptions;

public sealed class EmailAlreadyRegisteredException(Exception? innerException = null)
    : ConflictException("An account with this email already exists.", innerException);
