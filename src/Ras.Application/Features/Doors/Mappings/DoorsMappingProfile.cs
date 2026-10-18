using AutoMapper;
using Ras.Application.Features.Doors.Models;
using Ras.Domain.Doors.Models;
using Ras.Domain.Events.Models;

namespace Ras.Application.Features.Doors.Mappings;

/// <summary>
/// Entity → DTO mappings of the Doors feature.
/// </summary>
internal sealed class DoorsMappingProfile : Profile
{
    public DoorsMappingProfile()
    {
        CreateMap<Door, DoorDto>();
        CreateMap<AccessEvent, OpenDoorResponse>();
        CreateMap<Door, MyDoorDto>().ForCtorParam(nameof(MyDoorDto.HasLock), options => options.MapFrom(door => door.LockId != null));
    }
}
