using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute;
using TaskManager.Api.ErrorHandling;
using TaskManager.Application.Exceptions;
using TaskManager.Domain.Exceptions;

namespace TaskManager.Api.Tests.ErrorHandling;

public class GlobalExceptionHandlerTests
{
    private readonly IProblemDetailsService _problemDetailsService = Substitute.For<IProblemDetailsService>();
    private readonly RecordingLogger _logger = new();
    private readonly DefaultHttpContext _httpContext = new();
    private readonly GlobalExceptionHandler _handler;
    private ProblemDetails? _written;

    public GlobalExceptionHandlerTests()
    {
        _problemDetailsService
            .TryWriteAsync(Arg.Do<ProblemDetailsContext>(context => _written = context.ProblemDetails))
            .Returns(true);
        _handler = new GlobalExceptionHandler(_problemDetailsService, _logger);
    }

    public static TheoryData<Exception, int> BusinessExceptions => new()
    {
        { new DomainValidationException("title", "Title is required."), StatusCodes.Status400BadRequest },
        { new InvalidCredentialsException(), StatusCodes.Status401Unauthorized },
        { new NotFoundException("Task was not found."), StatusCodes.Status404NotFound },
        { new ConflictException("Email already exists."), StatusCodes.Status409Conflict },
        { new EmailAlreadyRegisteredException(), StatusCodes.Status409Conflict },
    };

    [Theory]
    [MemberData(nameof(BusinessExceptions))]
    public async Task TryHandleAsync_MapsBusinessExceptionsToTheirStatusCode(Exception exception, int expectedStatus)
    {
        var handled = await _handler.TryHandleAsync(_httpContext, exception, CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(expectedStatus, _httpContext.Response.StatusCode);
        Assert.Equal(expectedStatus, WrittenProblem.Status);
    }

    [Theory]
    [MemberData(nameof(BusinessExceptions))]
    public async Task TryHandleAsync_WithBusinessException_LogsNothing(Exception exception, int expectedStatus)
    {
        await _handler.TryHandleAsync(_httpContext, exception, CancellationToken.None);

        Assert.Equal(expectedStatus, _httpContext.Response.StatusCode);
        Assert.Empty(_logger.Entries);
    }

    [Fact]
    public async Task TryHandleAsync_WithBusinessException_ExposesItsMessageAsDetail()
    {
        await _handler.TryHandleAsync(_httpContext, new NotFoundException("Task was not found."), CancellationToken.None);

        Assert.Equal("Task was not found.", WrittenProblem.Detail);
    }

    [Fact]
    public async Task TryHandleAsync_WithValidationException_ExposesErrorsPerField()
    {
        var exception = new DomainValidationException("title", "Title is required.");

        await _handler.TryHandleAsync(_httpContext, exception, CancellationToken.None);

        var problem = Assert.IsType<ValidationProblemDetails>(_written);
        Assert.Equal(["Title is required."], problem.Errors["title"]);
    }

    [Fact]
    public async Task TryHandleAsync_WithUnexpectedException_Returns500WithoutLeakingDetails()
    {
        var exception = new InvalidOperationException("Connection string 'secret' is broken.");

        await _handler.TryHandleAsync(_httpContext, exception, CancellationToken.None);

        Assert.Equal(StatusCodes.Status500InternalServerError, _httpContext.Response.StatusCode);
        Assert.Equal(StatusCodes.Status500InternalServerError, WrittenProblem.Status);
        Assert.Equal("An unexpected error occurred.", WrittenProblem.Title);
        Assert.Null(WrittenProblem.Detail);
    }

    [Fact]
    public async Task TryHandleAsync_WithUnexpectedException_LogsItAsAnError()
    {
        var exception = new InvalidOperationException("Connection string 'secret' is broken.");

        await _handler.TryHandleAsync(_httpContext, exception, CancellationToken.None);

        var entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Same(exception, entry.Exception);
    }

    private ProblemDetails WrittenProblem
    {
        get
        {
            Assert.NotNull(_written);
            return _written;
        }
    }

    private sealed class RecordingLogger : ILogger<GlobalExceptionHandler>
    {
        public List<(LogLevel Level, Exception? Exception)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, exception));
        }
    }
}
