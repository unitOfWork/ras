using AutoMapper;
using MediatR;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Doors.Models;
using Ras.Domain.Common;
using Ras.Domain.Doors.Repositories;

namespace Ras.Application.Features.Doors.Queries.GetDoors;

internal sealed class GetDoorsHandler(IIdentityProvider identity, IDoorReadOnlyRepository doorRepository, IMapper mapper)
    : IRequestHandler<GetDoorsQuery, Result<IReadOnlyList<DoorDto>>>
{
    public async Task<Result<IReadOnlyList<DoorDto>>> Handle(GetDoorsQuery request, CancellationToken ct)
    {
        var doors = await doorRepository.GetAllAsync(identity.TenantId, ct);
        return Result.Success(mapper.Map<IReadOnlyList<DoorDto>>(doors));
    }
}
