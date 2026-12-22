using QestByQest.Application.Commitments;
using QestByQest.Domain.Enums;

namespace QestByQest.Application.Dashboard;

public record CategoryTotalDto(CommitmentCategory Category, decimal Amount);

public record SummaryDto(
    decimal MonthlyTotal,
    decimal PaidThisMonth,
    decimal DueThisMonth,
    decimal TotalRemaining,
    int CommitmentCount,
    int LongestRemainingMonths,
    decimal? MonthlyIncome,
    double? IncomeRatio,
    decimal? IncomeLeft,
    IReadOnlyList<CategoryTotalDto> ByCategory,
    IReadOnlyList<CommitmentDto> Upcoming);

public record ScheduleMonthDto(
    string Month,
    decimal Total,
    decimal Cumulative,
    int Count,
    IReadOnlyList<string> Payouts);

public record ScheduleDto(IReadOnlyList<ScheduleMonthDto> Months);
