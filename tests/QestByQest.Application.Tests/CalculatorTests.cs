using QestByQest.Application.Commitments;
using QestByQest.Application.Dashboard;
using QestByQest.Domain.Entities;
using QestByQest.Domain.Enums;

namespace QestByQest.Application.Tests;

public class CalculatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    // The nine rows of the original Excel sheet: (remaining months, monthly amount).
    private static readonly (int Months, decimal Amount)[] Excel =
    [
        (11, 2450), (23, 850), (3, 1450), (17, 7080), (3, 2000),
        (17, 2200), (3, 2000), (10, 1000), (2, 5910)
    ];

    private static Commitment Create(
        int? remaining, decimal amount, int? total = null, DateOnly? start = null,
        bool openEnded = false, int dueDay = 1, Commitment? existing = null)
    {
        var commitment = existing ?? new Commitment();
        CommitmentService.Apply(commitment, new CommitmentRequest(
            "item", CommitmentCategory.Other, null, amount, openEnded, total, remaining, start,
            dueDay, null, null, null), Today);
        return commitment;
    }

    private static void Pay(Commitment c, DateOnly period) =>
        c.Payments.Add(new Payment { CommitmentId = c.Id, Period = period, Amount = c.MonthlyAmount });

    private static List<Commitment> ExcelCommitments() =>
        Excel.Select(x => Create(x.Months, x.Amount)).ToList();

    [Fact]
    public void Summary_matches_the_excel_sheet()
    {
        var summary = DashboardCalculator.Summary(ExcelCommitments(), Today, 40_000m);

        Assert.Equal(24_940m, summary.MonthlyTotal);
        Assert.Equal(242_430m, summary.TotalRemaining);
        Assert.Equal(9, summary.CommitmentCount);
        Assert.Equal(23, summary.LongestRemainingMonths);
        Assert.Equal(0.6235, summary.IncomeRatio);
        Assert.Equal(15_060m, summary.IncomeLeft);
    }

    [Theory]
    [InlineData(1, 24_940)]
    [InlineData(2, 24_940)]
    [InlineData(3, 19_030)]
    [InlineData(4, 13_580)]
    [InlineData(11, 12_580)]
    [InlineData(12, 10_130)]
    [InlineData(18, 850)]
    [InlineData(24, 0)]
    public void Schedule_matches_the_excel_sheet(int month, decimal expected)
    {
        var schedule = DashboardCalculator.Schedule(ExcelCommitments(), Today, 120);

        Assert.Equal(expected, schedule.Months[month - 1].Total);
        Assert.Equal(242_430m, schedule.Months[^1].Cumulative);
    }

    [Fact]
    public void A_month_that_passes_counts_as_paid()
    {
        var commitment = Create(remaining: 5, amount: 100);

        Assert.Equal(5, CommitmentCalculator.RemainingMonths(commitment, Today));
        Assert.Equal(3, CommitmentCalculator.RemainingMonths(commitment, Today.AddMonths(2)));
        Assert.Equal(CommitmentStatus.Completed, CommitmentCalculator.Status(commitment, Today.AddMonths(5)));
    }

    [Fact]
    public void Marking_paid_closes_the_current_month_once()
    {
        var commitment = Create(remaining: 5, amount: 100, dueDay: 20);
        Pay(commitment, new DateOnly(2026, 12, 1));

        Assert.Equal(4, CommitmentCalculator.RemainingMonths(commitment, Today));
        Assert.Equal(new DateOnly(2027, 1, 20), CommitmentCalculator.NextDueDate(commitment, Today));
        // Once December ends the same payment must not be counted twice.
        Assert.Equal(4, CommitmentCalculator.RemainingMonths(commitment, new DateOnly(2027, 1, 5)));
    }

    [Fact]
    public void Editing_keeps_the_entered_remaining_months_after_a_payment()
    {
        var commitment = Create(remaining: 5, amount: 100, total: 12);
        Pay(commitment, new DateOnly(2026, 12, 1));

        Create(remaining: 4, amount: 100, total: 12, existing: commitment);

        Assert.Equal(4, CommitmentCalculator.RemainingMonths(commitment, Today));
    }

    [Fact]
    public void Open_ended_is_monthly_but_has_no_remaining_total()
    {
        var rent = Create(remaining: null, amount: 2200, openEnded: true);

        var summary = DashboardCalculator.Summary([rent], Today, null);
        var schedule = DashboardCalculator.Schedule([rent], Today, 120);

        Assert.Equal(2200m, summary.MonthlyTotal);
        Assert.Equal(0m, summary.TotalRemaining);
        Assert.Equal(0, summary.LongestRemainingMonths);
        Assert.All(schedule.Months, m => Assert.Equal(2200m, m.Total));
    }

    [Fact]
    public void A_future_commitment_is_upcoming_and_not_due_yet()
    {
        var later = Create(remaining: null, amount: 500, total: 3, start: new DateOnly(2027, 2, 1), dueDay: 31);

        Assert.Equal(CommitmentStatus.Upcoming, CommitmentCalculator.Status(later, Today));
        Assert.Equal(new DateOnly(2027, 2, 28), CommitmentCalculator.NextDueDate(later, Today));
        Assert.Equal(0m, DashboardCalculator.Summary([later], Today, null).MonthlyTotal);
        Assert.Equal(1500m, DashboardCalculator.Summary([later], Today, null).TotalRemaining);
    }

    [Theory]
    [InlineData(null, null, false)]
    [InlineData(5, 3, false)]
    [InlineData(3, 5, true)]
    [InlineData(3, null, true)]
    public void Validator_checks_month_fields(int? remaining, int? total, bool valid)
    {
        var request = new CommitmentRequest(
            "item", CommitmentCategory.Device, null, 100, false, total, remaining, null, 1, null, null, null);

        Assert.Equal(valid, new CommitmentRequestValidator().Validate(request).IsValid);
    }
}
