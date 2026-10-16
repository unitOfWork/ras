using FluentValidation;
using MediatR;
using Ras.Application.Common.Validation;
using Ras.Domain.Common;
using Xunit;

namespace Ras.UnitTests.Application.Common.Validation;

public class ValidationBehaviorTests
{
    private bool _handlerCalled;

    [Fact]
    public async Task Handle_ValidRequestWithResult_ReachesHandler()
    {
        var behavior = new ValidationBehavior<TestCommand, Result>([new TestCommandValidator()]);

        var result = await behavior.Handle(new TestCommand("Door", 1), Handler(Result.Success()), CancellationToken.None);

        Assert.True(_handlerCalled);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Handle_InvalidRequestWithResult_SkipsHandlerAndReturnsAllFieldErrors()
    {
        var behavior = new ValidationBehavior<TestCommand, Result>([new TestCommandValidator()]);

        var result = await behavior.Handle(new TestCommand("", 0), Handler(Result.Success()), CancellationToken.None);

        Assert.False(_handlerCalled);
        AssertFieldErrors(result);
    }

    [Fact]
    public async Task Handle_ValidRequestWithResultOfT_ReachesHandler()
    {
        var behavior = new ValidationBehavior<TestQuery, Result<int>>([new TestQueryValidator()]);

        var result = await behavior.Handle(new TestQuery("Door", 1), Handler(Result.Success(42)), CancellationToken.None);

        Assert.True(_handlerCalled);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public async Task Handle_InvalidRequestWithResultOfT_SkipsHandlerAndReturnsAllFieldErrors()
    {
        var behavior = new ValidationBehavior<TestQuery, Result<int>>([new TestQueryValidator()]);

        var result = await behavior.Handle(new TestQuery("", 0), Handler(Result.Success(42)), CancellationToken.None);

        Assert.False(_handlerCalled);
        AssertFieldErrors(result);
    }

    [Fact]
    public async Task Handle_TwoValidatorsFailingOnDifferentFields_ReturnsEachFieldMessageOnce()
    {
        var behavior = new ValidationBehavior<TestCommand, Result>([new NameOnlyValidator(), new CountOnlyValidator()]);

        var result = await behavior.Handle(new TestCommand("", 0), Handler(Result.Success()), CancellationToken.None);

        Assert.False(_handlerCalled);
        var validation = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(2, validation.Errors.Count);
        Assert.All(validation.Errors.Values, messages => Assert.Single(messages));
    }

    private RequestHandlerDelegate<TResponse> Handler<TResponse>(TResponse response) => _ =>
    {
        _handlerCalled = true;
        return Task.FromResult(response);
    };

    private static void AssertFieldErrors(Result result)
    {
        Assert.True(result.IsFailure);
        var validation = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(["count", "name"], validation.Errors.Keys.Order());
        Assert.Equal(["'Name' must not be empty."], validation.Errors["name"]);
    }

    public sealed record TestCommand(string Name, int Count) : IRequest<Result>;

    public sealed record TestQuery(string Name, int Count) : IRequest<Result<int>>;

    private sealed class TestCommandValidator : AbstractValidator<TestCommand>
    {
        public TestCommandValidator()
        {
            RuleFor(command => command.Name).NotEmpty();
            RuleFor(command => command.Count).GreaterThan(0);
        }
    }

    private sealed class NameOnlyValidator : AbstractValidator<TestCommand>
    {
        public NameOnlyValidator() => RuleFor(command => command.Name).NotEmpty();
    }

    private sealed class CountOnlyValidator : AbstractValidator<TestCommand>
    {
        public CountOnlyValidator() => RuleFor(command => command.Count).GreaterThan(0);
    }

    private sealed class TestQueryValidator : AbstractValidator<TestQuery>
    {
        public TestQueryValidator()
        {
            RuleFor(query => query.Name).NotEmpty();
            RuleFor(query => query.Count).GreaterThan(0);
        }
    }
}
