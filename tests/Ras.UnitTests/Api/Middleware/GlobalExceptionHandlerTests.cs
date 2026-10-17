using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ras.Api.Middleware;
using Ras.Application.Common.Exceptions;
using Ras.Domain.Doors.Models;
using Xunit;

namespace Ras.UnitTests.Api.Middleware;

public class GlobalExceptionHandlerTests
{
    private readonly CapturingLogger _logger = new();

    [Fact]
    public async Task TryHandleAsync_Production_Returns500WithoutExceptionMessageAndWithTraceId()
    {
        var (context, body) = CreateContext();

        var handled = await CreateHandler(Environments.Production).TryHandleAsync(context, new InvalidOperationException("db password is wrong"), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(500, context.Response.StatusCode);
        var problem = ReadBody(body);
        Assert.DoesNotContain("db password is wrong", problem.GetRawText(), StringComparison.Ordinal);
        Assert.False(problem.TryGetProperty("detail", out _));
        Assert.True(problem.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task TryHandleAsync_Development_Returns500WithExceptionMessageInDetail()
    {
        var (context, body) = CreateContext();

        await CreateHandler(Environments.Development).TryHandleAsync(context, new InvalidOperationException("db password is wrong"), CancellationToken.None);

        Assert.Equal(500, context.Response.StatusCode);
        Assert.Equal("db password is wrong", ReadBody(body).GetProperty("detail").GetString());
    }

    [Fact]
    public async Task TryHandleAsync_RequestAbortedByClient_ReturnsTrueWritesNothingAndLogsNoError()
    {
        var (context, body) = CreateContext();
        context.RequestAborted = new CancellationToken(canceled: true);

        var handled = await CreateHandler(Environments.Production).TryHandleAsync(context, new OperationCanceledException(), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(0, body.Length);
        Assert.DoesNotContain(LogLevel.Error, _logger.Levels);
    }

    [Fact]
    public async Task TryHandleAsync_ConflictException_Returns409WithItsCodeAndLogsNoError()
    {
        var (context, body) = CreateContext();

        var handled = await CreateHandler(Environments.Production).TryHandleAsync(context, new ConflictException(DoorErrors.NameTaken), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(409, context.Response.StatusCode);
        Assert.Equal("Door.NameTaken", ReadBody(body).GetProperty("code").GetString());
        Assert.DoesNotContain(LogLevel.Error, _logger.Levels);
    }

    private GlobalExceptionHandler CreateHandler(string environmentName) => new(_logger, new TestEnvironment(environmentName));

    // The handler writes through the request's services, like in the app: logging, and ProblemDetails with its traceId.
    private static (DefaultHttpContext Context, MemoryStream Body) CreateContext()
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddProblemDetails(options => options.CustomizeProblemDetails = ProblemDetailsMapping.AddTraceId)
            .BuildServiceProvider();
        var body = new MemoryStream();
        var context = new DefaultHttpContext { RequestServices = services };
        context.Response.Body = body;
        return (context, body);
    }

    private static JsonElement ReadBody(MemoryStream body)
    {
        body.Position = 0;
        return JsonDocument.Parse(body).RootElement;
    }

    private sealed class CapturingLogger : ILogger<GlobalExceptionHandler>
    {
        public List<LogLevel> Levels { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Levels.Add(logLevel);
    }

    private sealed class TestEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "Ras.Api";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
