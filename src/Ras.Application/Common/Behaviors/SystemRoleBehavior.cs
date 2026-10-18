using MediatR;
using Ras.Application.Common.Helpers;
using Ras.Application.Common.Models;
using Ras.Application.Common.Ports;
using Ras.Application.Common.Security;
using Ras.Domain.Common;

namespace Ras.Application.Common.Behaviors;

/// <summary>
/// MediatR middleware : Checks if the current user has the required system role to execute the request.
/// </summary>
internal sealed class SystemRoleBehavior<TRequest, TResponse>(IIdentityProvider identityProvider) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull, IRequiresSystemRole
    where TResponse : Result
{
    public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct) =>
        identityProvider.SystemRole == request.RequiredRole ? next(ct)
            : Task.FromResult(ResultFailure<TResponse>.Create(AuthorizationErrors.SystemRoleRequired(request.RequiredRole)));
}
