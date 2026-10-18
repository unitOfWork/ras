using MediatR;
using Ras.Application.Features.Users.Models;
using Ras.Domain.Common;

namespace Ras.Application.Features.Users.Queries.GetMyProfile;

public sealed record GetMyProfileQuery : IRequest<Result<MyProfileDto>>;
