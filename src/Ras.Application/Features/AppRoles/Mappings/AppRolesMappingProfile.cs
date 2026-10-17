using AutoMapper;
using Ras.Application.Features.AppRoles.Models;
using Ras.Domain.AppRoles.Models;

namespace Ras.Application.Features.AppRoles.Mappings;

/// <summary>
/// Entity → DTO mappings of the AppRoles feature.
/// </summary>
internal sealed class AppRolesMappingProfile : Profile
{
    public AppRolesMappingProfile() => CreateMap<AppRole, AppRoleDto>();
}
