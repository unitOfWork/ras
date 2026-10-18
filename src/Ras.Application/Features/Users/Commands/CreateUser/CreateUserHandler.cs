using AutoMapper;
using MediatR;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Identity.Ports;
using Ras.Application.Features.Users.Models;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;

namespace Ras.Application.Features.Users.Commands.CreateUser;

// No UoW since Identity's UserManager.CreateAsync() is transactional.
internal sealed class CreateUserHandler(IIdentityProvider identity, IUserRepository userRepository, ICredentialsService credentialsService, TimeProvider timeProvider, IMapper mapper)
    : IRequestHandler<CreateUserCommand, Result<UserDto>>
{
    public async Task<Result<UserDto>> Handle(CreateUserCommand request, CancellationToken ct)
    {
        var email = request.Email.Trim();
        var user = User.Create(identity.TenantId, request.FirstName, request.LastName, request.SystemRole, timeProvider.GetUtcNow());
        userRepository.Add(user);

        var created = await credentialsService.CreateAsync(user.Id, email, request.Password, ct);
        if (created.IsFailure)
        {
            return Result.Failure<UserDto>(created.Error);
        }

        return Result.Success(mapper.Map<UserDto>(user) with { Email = email });
    }
}
