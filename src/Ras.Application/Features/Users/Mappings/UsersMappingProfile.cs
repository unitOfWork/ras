using AutoMapper;
using Ras.Application.Features.Users.Models;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.Users.Mappings;

/// <summary>
/// Entity → DTO mappings of the Users feature.
/// </summary>
internal sealed class UsersMappingProfile : Profile
{
    // The email belongs to the credentials, not the User: the handlers set it.
    public UsersMappingProfile()
    {
        CreateMap<User, UserDto>().ForCtorParam(nameof(UserDto.Email), options => options.MapFrom(_ => string.Empty));
        CreateMap<User, MyProfileDto>().ForCtorParam(nameof(MyProfileDto.Email), options => options.MapFrom(_ => string.Empty));
        CreateMap<UserDetails, UserDto>();
    }
}
