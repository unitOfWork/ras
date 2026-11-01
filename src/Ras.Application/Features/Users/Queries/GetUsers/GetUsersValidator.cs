using FluentValidation;

namespace Ras.Application.Features.Users.Queries.GetUsers;

internal sealed class GetUsersValidator : AbstractValidator<GetUsersQuery>
{
    public GetUsersValidator()
    {
        RuleFor(query => query.Limit).InclusiveBetween(1, 100);

        RuleFor(query => query.Cursor)
            .Must(cursor => cursor is null || UsersCursor.Decode(cursor) is not null)
            .WithMessage("'Cursor' is not valid: send back the nextCursor of a previous page.");
    }
}
