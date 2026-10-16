using MediatR;
using Ras.Application.Features.Identity.Models;
using Ras.Domain.Common;

namespace Ras.Application.Features.Identity.Queries.GetMe;

public sealed record GetMeQuery : IRequest<Result<MeDto>>;
