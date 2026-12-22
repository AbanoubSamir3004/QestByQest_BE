using System.Globalization;
using QestByQest.Application.Commitments;
using QestByQest.Domain.Entities;

namespace QestByQest.Application.Dashboard;

public static class DashboardCalculator
{
    public const int MaxMonths = 120;

    public static SummaryDto Summary(IReadOnlyList<Commitment> items, DateOnly today, decimal? income)
    {
        var dtos = items.Select(c => CommitmentCalculator.ToDto(c, today)).ToList();
        var thisMonth = dtos.Where(d => d.DueThisMonth).ToList();
        var open = dtos.Where(d => d.Status != CommitmentStatus.Completed).ToList();

        var monthlyTotal = thisMonth.Sum(d => d.MonthlyAmount);
        var paid = thisMonth.Where(d => d.CurrentMonthPaid).Sum(d => d.MonthlyAmount);

        return new SummaryDto(
            monthlyTotal,
            paid,
            monthlyTotal - paid,
            dtos.Sum(d => d.RemainingAmount ?? 0),
            open.Count,
            dtos.Max(d => d.RemainingMonths) ?? 0,
            income,
            income is > 0 ? Math.Round((double)(monthlyTotal / income.Value), 4) : null,
            income - monthlyTotal,
            thisMonth.GroupBy(d => d.Category)
                .Select(g => new CategoryTotalDto(g.Key, g.Sum(d => d.MonthlyAmount)))
                .OrderByDescending(x => x.Amount)
                .ToList(),
            open.Where(d => d.NextDueDate is not null)
                .OrderBy(d => d.NextDueDate)
                .Take(5)
                .ToList());
    }

    /// <summary>Outstanding amount per month, starting with the current month.</summary>
    public static ScheduleDto Schedule(IReadOnlyList<Commitment> items, DateOnly today, int months)
    {
        var first = CommitmentCalculator.MonthOf(today);
        var result = new List<ScheduleMonthDto>(months);
        decimal cumulative = 0;

        for (var i = 0; i < months; i++)
        {
            var month = first.AddMonths(i);
            var due = items.Where(c => CommitmentCalculator.IsOutstanding(c, month, today)).ToList();
            var total = due.Sum(c => c.MonthlyAmount);
            cumulative += total;
            result.Add(new ScheduleMonthDto(
                month.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                total,
                cumulative,
                due.Count,
                items.Where(c => c.PayoutMonth == month).Select(c => c.Name).ToList()));
        }
        return new ScheduleDto(result);
    }
}
