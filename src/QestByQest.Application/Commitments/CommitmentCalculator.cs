using QestByQest.Domain.Entities;

namespace QestByQest.Application.Commitments;

/// <summary>
/// All installment math in one place. A month that has ended counts as paid; the current
/// and future months count as paid only when the user confirmed them.
/// </summary>
public static class CommitmentCalculator
{
    public static DateOnly MonthOf(DateOnly date) => new(date.Year, date.Month, 1);

    public static int MonthsBetween(DateOnly from, DateOnly to) =>
        (to.Year - from.Year) * 12 + to.Month - from.Month;

    /// <summary>True when the commitment has an installment in the given month.</summary>
    public static bool CoversMonth(Commitment c, DateOnly month)
    {
        var offset = MonthsBetween(c.StartDate, month);
        if (offset < 0) return false;
        return c.IsOpenEnded || offset < (c.TotalMonths ?? 0);
    }

    public static bool IsConfirmed(Commitment c, DateOnly month) =>
        c.Payments.Any(p => p.Period == MonthOf(month));

    /// <summary>True when this month still has to be paid.</summary>
    public static bool IsOutstanding(Commitment c, DateOnly month, DateOnly today) =>
        MonthOf(month) >= MonthOf(today) && CoversMonth(c, month) && !IsConfirmed(c, month);

    public static int PaidMonths(Commitment c, DateOnly today)
    {
        var current = MonthOf(today);
        var elapsed = Math.Max(0, MonthsBetween(c.StartDate, current));
        if (!c.IsOpenEnded) elapsed = Math.Min(elapsed, c.TotalMonths ?? 0);
        return elapsed + c.Payments.Count(p => p.Period >= current && CoversMonth(c, p.Period));
    }

    public static int? RemainingMonths(Commitment c, DateOnly today) =>
        c.IsOpenEnded ? null : Math.Max(0, (c.TotalMonths ?? 0) - PaidMonths(c, today));

    public static DateOnly DueDateIn(Commitment c, DateOnly month) =>
        new(month.Year, month.Month, Math.Min(c.DueDay, DateTime.DaysInMonth(month.Year, month.Month)));

    public static DateOnly? NextDueDate(Commitment c, DateOnly today)
    {
        var month = MonthOf(today) > MonthOf(c.StartDate) ? MonthOf(today) : MonthOf(c.StartDate);
        // Each confirmed payment can push the next due date out by at most one month.
        for (var i = 0; i <= c.Payments.Count; i++, month = month.AddMonths(1))
        {
            if (!CoversMonth(c, month)) return null;
            if (!IsConfirmed(c, month)) return DueDateIn(c, month);
        }
        return null;
    }

    public static CommitmentStatus Status(Commitment c, DateOnly today)
    {
        if (!c.IsOpenEnded && RemainingMonths(c, today) == 0) return CommitmentStatus.Completed;
        return MonthOf(c.StartDate) > MonthOf(today) ? CommitmentStatus.Upcoming : CommitmentStatus.Active;
    }

    public static CommitmentDto ToDto(Commitment c, DateOnly today)
    {
        var paid = PaidMonths(c, today);
        var remaining = RemainingMonths(c, today);
        var total = c.IsOpenEnded ? null : c.TotalMonths;

        return new CommitmentDto(
            c.Id, c.Name, c.Category, c.Provider, c.MonthlyAmount, c.IsOpenEnded, total, remaining, paid,
            remaining * c.MonthlyAmount,
            paid * c.MonthlyAmount,
            total is > 0 ? Math.Round((double)paid / total.Value, 4) : null,
            c.StartDate,
            total is > 0 ? MonthOf(c.StartDate).AddMonths(total.Value - 1) : null,
            c.DueDay,
            NextDueDate(c, today),
            CoversMonth(c, today) && IsConfirmed(c, today),
            CoversMonth(c, today),
            Status(c, today),
            c.OriginalTotalPrice,
            c.PayoutMonth,
            c.Notes);
    }
}
