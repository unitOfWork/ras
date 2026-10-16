using MediatR;
using Ras.Application.Features.Doors.Models;
using Ras.Domain.Common;

namespace Ras.Application.Features.Doors.Commands.OpenDoor;

public sealed record OpenDoorCommand(Guid DoorId) : IRequest<Result<OpenDoorResponse>>;
