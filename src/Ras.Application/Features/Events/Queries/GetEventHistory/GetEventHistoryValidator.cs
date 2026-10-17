using FluentValidation;
using Ras.Domain.Events.Models;

namespace Ras.Application.Features.Events.Queries.GetEventHistory;

internal sealed class GetEventHistoryValidator : AbstractValidator<GetEventHistoryQuery>
{
    private static readonly string[] _outcomes = Enum.GetNames<EventOutcome>();

    public GetEventHistoryValidator()
    {
        // By name only: Enum.TryParse would also accept "1".
        RuleFor(query => query.Outcome)
            .Must(outcome => outcome is null || _outcomes.Contains(outcome, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"'Outcome' must be one of: {string.Join(", ", _outcomes)}.");

        RuleFor(query => query.To)
            .GreaterThan(query => query.From)
            .When(query => query.From.HasValue && query.To.HasValue)
            .WithMessage("'To' must be after 'From'.");

        RuleFor(query => query.Limit).InclusiveBetween(1, 100);

        RuleFor(query => query.Cursor)
            .Must(cursor => cursor is null || EventHistoryCursor.Decode(cursor) is not null)
            .WithMessage("'Cursor' is not valid: send back the nextCursor of a previous page.");
    }
}
