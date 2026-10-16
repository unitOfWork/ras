using MediatR;
using Ras.Domain.Common;

namespace Ras.Application.Features.Identity.Commands.Login;

/// <summary>
/// Logs a user in with email and password; returns the user's id.
/// </summary>
public sealed record LoginCommand(string Email, string Password) : IRequest<Result<Guid>>;
