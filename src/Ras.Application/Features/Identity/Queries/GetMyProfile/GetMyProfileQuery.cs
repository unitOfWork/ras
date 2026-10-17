using MediatR;
using Ras.Application.Features.Identity.Models;
using Ras.Domain.Common;

namespace Ras.Application.Features.Identity.Queries.GetMyProfile;

public sealed record GetMyProfileQuery : IRequest<Result<MyProfileDto>>;
