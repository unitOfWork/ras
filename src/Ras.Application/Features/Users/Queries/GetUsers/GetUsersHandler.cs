using AutoMapper;
using MediatR;
using Ras.Application.Common.Models;
using Ras.Application.Common.Ports;
using Ras.Application.Features.Users.Models;
using Ras.Domain.Common;
using Ras.Domain.Users.Repositories;

namespace Ras.Application.Features.Users.Queries.GetUsers;

internal sealed class GetUsersHandler(IIdentityProvider identity, IUserReadOnlyRepository userRepository, IMapper mapper)
    : IRequestHandler<GetUsersQuery, Result<PagedResult<UserDto>>>
{
    public async Task<Result<PagedResult<UserDto>>> Handle(GetUsersQuery request, CancellationToken ct)
    {
        var cursorPosition = request.Cursor is null ? null : UsersCursor.Decode(request.Cursor);

        var rows = await userRepository.GetPageAsync(identity.TenantId, cursorPosition, request.Limit + 1, ct);
        if (rows.Count <= request.Limit)
        {
            return Result.Success(new PagedResult<UserDto>(mapper.Map<IReadOnlyList<UserDto>>(rows), null));
        }

        var items = rows.Take(request.Limit).ToList();
        var last = items[^1];
        return Result.Success(new PagedResult<UserDto>(mapper.Map<IReadOnlyList<UserDto>>(items), UsersCursor.Encode(last.LastName, last.FirstName, last.Id)));
    }
}
