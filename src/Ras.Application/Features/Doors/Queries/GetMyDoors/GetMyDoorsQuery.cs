using MediatR;
using Ras.Application.Features.Doors.Models;
using Ras.Domain.Common;

namespace Ras.Application.Features.Doors.Queries.GetMyDoors;

public sealed record GetMyDoorsQuery : IRequest<Result<IReadOnlyList<MyDoorDto>>>;
