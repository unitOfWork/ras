using AutoMapper;
using Ras.Application.Features.Events.Models;
using Ras.Domain.Events.Models;

namespace Ras.Application.Features.Events.Mappings;

/// <summary>
/// Entity → DTO mappings of the Events feature.
/// </summary>
internal sealed class EventsMappingProfile : Profile
{
    public EventsMappingProfile() => CreateMap<AccessEventDetails, EventHistoryDto>();
}
