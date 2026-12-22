using QestByQest.Application.Abstractions;

namespace QestByQest.Application.Dashboard;

public class DashboardService(
    ICommitmentRepository commitments,
    ISettingsRepository settings,
    ICurrentUserService currentUser,
    IDateTimeProvider clock) : IDashboardService
{
    public async Task<SummaryDto> GetSummaryAsync(CancellationToken ct)
    {
        var items = await commitments.ListAsync(currentUser.UserId, ct);
        var userSettings = await settings.FindAsync(currentUser.UserId, ct);
        return DashboardCalculator.Summary(items, clock.Today, userSettings?.MonthlyIncome);
    }

    public async Task<ScheduleDto> GetScheduleAsync(int months, CancellationToken ct)
    {
        var items = await commitments.ListAsync(currentUser.UserId, ct);
        return DashboardCalculator.Schedule(items, clock.Today, Math.Clamp(months, 1, DashboardCalculator.MaxMonths));
    }
}
