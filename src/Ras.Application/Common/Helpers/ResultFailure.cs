using System.Reflection;
using Ras.Domain.Common;

namespace Ras.Application.Common.Helpers;

/// <summary>
/// Builds a failed <typeparamref name="TResponse"/> (<see cref="Result"/> or <see cref="Result{T}"/>) from an error,
/// for pipeline behaviors that stop a request before its handler.
/// </summary>
internal static class ResultFailure<TResponse>
    where TResponse : Result
{
    // Built once per response type: the generic Result.Failure<T> can only be reached through reflection here.
    public static readonly Func<Error, TResponse> Create = Build();

    private static Func<Error, TResponse> Build()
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

        throw new InvalidOperationException($"Pipeline behaviors support Result and Result<T>, not {typeof(TResponse).Name}.");
    }
}
