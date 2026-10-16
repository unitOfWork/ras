using System.Reflection;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Ras.Domain.Common;

namespace Ras.Application.Common.Validation;

/// <summary>
/// Runs every validator of the request before its handler. Invalid input is returned as a failed result carrying a
/// <see cref="ValidationError"/>, never thrown, and the handler is not called.
/// </summary>
internal sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    // Built once per response type: the generic Result.Failure<T> can only be reached through reflection here.
    private static readonly Func<Error, TResponse> _failure = CreateFailure();

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (!validators.Any())
        {
            return await next(cancellationToken);
        }

        // Sequential, one call per validator: a shared ValidationContext would make every result carry every failure.
        var failures = new List<ValidationFailure>();
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, cancellationToken);
            failures.AddRange(result.Errors);
        }

        var errors = failures
            .GroupBy(failure => ValidationKeys.ToCamelCase(failure.PropertyName))
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray());

        return errors.Count == 0 ? await next(cancellationToken) : _failure(new ValidationError(errors));
    }

    private static Func<Error, TResponse> CreateFailure()
    {
        if (typeof(TResponse) == typeof(Result))
        {
            return error => (TResponse)Result.Failure(error);
        }

        if (typeof(TResponse).IsGenericType && typeof(TResponse).GetGenericTypeDefinition() == typeof(Result<>))
        {
            return typeof(Result)
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Single(method => method.Name == nameof(Result.Failure) && method.IsGenericMethodDefinition)
                .MakeGenericMethod(typeof(TResponse).GetGenericArguments()[0])
                .CreateDelegate<Func<Error, TResponse>>();
        }

        throw new InvalidOperationException($"ValidationBehavior supports Result and Result<T>, not {typeof(TResponse).Name}.");
    }
}
