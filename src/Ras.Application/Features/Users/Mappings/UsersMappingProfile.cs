using AutoMapper;
using Ras.Application.Features.Users.Models;
using Ras.Domain.Users.Models;

namespace Ras.Application.Features.Users.Mappings;

/// <summary>
/// Entity → DTO mappings of the Users feature.
/// </summary>
internal sealed class UsersMappingProfile : Profile
{
    public UsersMappingProfile() =>
        // The email belongs to the credentials, not the User: the handler sets it.
        CreateMap<User, UserDto>().ForCtorParam(nameof(UserDto.Email), options => options.MapFrom(_ => string.Empty));
}
