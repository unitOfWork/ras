using MediatR;
using Ras.Application.Common.Helpers;
using Ras.Application.Common.Models;
using Ras.Application.Common.Ports;
using Ras.Application.Security;
using Ras.Domain.Common;

namespace Ras.Application.Common.Behaviors;

/// <summary>
/// Stops a request marked <see cref="IRequiresSystemRole"/> when the caller doesn't have the required system role:
/// the handler is not called and the result is a 403 <see cref="AuthorizationErrors.SystemRoleRequired"/>.
/// </summary>
internal sealed class SystemRoleBehavior<TRequest, TResponse>(IIdentityProvider identityProvider) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull, IRequiresSystemRole
    where TResponse : Result
{
    public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken) =>
        identityProvider.SystemRole == request.RequiredRole ? next(cancellationToken)
            : Task.FromResult(ResultFailure<TResponse>.Create(AuthorizationErrors.SystemRoleRequired(request.RequiredRole)));
}
