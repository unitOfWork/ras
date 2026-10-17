using AutoMapper;
using Ras.Application.Features.Identity.Models;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.Identity.Mappings;

/// <summary>
/// Entity → DTO mappings of the Identity feature.
/// </summary>
internal sealed class IdentityMappingProfile : Profile
{
    public IdentityMappingProfile() =>
        // ForCtorParam fills everything except Email (it's UserCreds not User) 
        CreateMap<User, MyProfileDto>().ForCtorParam(nameof(MyProfileDto.Email), options => options.MapFrom(_ => string.Empty));
}
