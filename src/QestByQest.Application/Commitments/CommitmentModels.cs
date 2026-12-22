using FluentValidation;
using QestByQest.Domain.Enums;

namespace QestByQest.Application.Commitments;

public enum CommitmentStatus
{
    Active,
    Upcoming,
    Completed
}

/// <summary>
/// Provide either <see cref="RemainingMonths"/> (quick entry of an existing installment)
/// or <see cref="StartDate"/>. Open ended commitments need neither.
/// </summary>
public record CommitmentRequest(
    string Name,
    CommitmentCategory Category,
    string? Provider,
    decimal MonthlyAmount,
    bool IsOpenEnded,
    int? TotalMonths,
    int? RemainingMonths,
    DateOnly? StartDate,
    int DueDay,
    decimal? OriginalTotalPrice,
    DateOnly? PayoutMonth,
    string? Notes);

public record CommitmentDto(
    Guid Id,
    string Name,
    CommitmentCategory Category,
    string? Provider,
    decimal MonthlyAmount,
    bool IsOpenEnded,
    int? TotalMonths,
    int? RemainingMonths,
    int PaidMonths,
    decimal? RemainingAmount,
    decimal PaidAmount,
    double? Progress,
    DateOnly StartDate,
    DateOnly? EndDate,
    int DueDay,
    DateOnly? NextDueDate,
    bool CurrentMonthPaid,
    bool DueThisMonth,
    CommitmentStatus Status,
    decimal? OriginalTotalPrice,
    DateOnly? PayoutMonth,
    string? Notes);

public record PayRequest(string? Period);
public record PaymentDto(string Period, decimal Amount, DateTime PaidAtUtc);

public class CommitmentRequestValidator : AbstractValidator<CommitmentRequest>
{
    public const int MaxMonths = 600;

    public CommitmentRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Provider).MaximumLength(80);
        RuleFor(x => x.Notes).MaximumLength(500);
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.MonthlyAmount).GreaterThan(0).LessThanOrEqualTo(1_000_000_000m).PrecisionScale(18, 2, true);
        RuleFor(x => x.DueDay).InclusiveBetween(1, 31);

        RuleFor(x => x.OriginalTotalPrice)
            .Must(v => v is null or (> 0 and <= 1_000_000_000_000m))
            .WithMessage("Total price must be greater than zero.");
        RuleFor(x => x.StartDate)
            .Must(v => v is null || (v.Value.Year is >= 1990 and <= 2100))
            .WithMessage("Start date is out of range.");

        When(x => !x.IsOpenEnded, () =>
        {
            RuleFor(x => x.TotalMonths)
                .Must(v => v is null or (>= 1 and <= MaxMonths))
                .WithMessage($"Total months must be between 1 and {MaxMonths}.");
            RuleFor(x => x.TotalMonths)
                .Must((r, total) => total is not null || r.RemainingMonths is not null)
                .WithMessage("Total months or remaining months is required.");
            RuleFor(x => x.RemainingMonths)
                .Must(v => v is null or (>= 1 and <= MaxMonths))
                .WithMessage($"Remaining months must be between 1 and {MaxMonths}.");
            RuleFor(x => x.RemainingMonths)
                .Must((r, remaining) => remaining is not null || r.StartDate is not null)
                .WithMessage("Remaining months or start date is required.");
            RuleFor(x => x.RemainingMonths)
                .Must((r, remaining) => remaining is null || r.TotalMonths is null || remaining <= r.TotalMonths)
                .WithMessage("Remaining months cannot exceed total months.");
        });
    }
}
