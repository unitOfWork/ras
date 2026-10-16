using MediatR;
using Ras.Domain.Common;

namespace Ras.Application.Features.Identity.Commands.Refresh;

/// <summary>
/// Exchanges a refresh token for new tokens; returns the user's id.
/// </summary>
public sealed record RefreshCommand(string RefreshToken) : IRequest<Result<Guid>>;
