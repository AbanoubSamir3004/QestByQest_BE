using Microsoft.AspNetCore.Mvc;
using QestByQest.Application.Abstractions;
using QestByQest.Application.Dashboard;

namespace QestByQest.Api.Controllers;

[ApiController]
[Route("api/v1/dashboard")]
public class DashboardController(IDashboardService dashboard) : ControllerBase
{
    [HttpGet("summary")]
    public Task<SummaryDto> Summary(CancellationToken ct) => dashboard.GetSummaryAsync(ct);

    [HttpGet("schedule")]
    public Task<ScheduleDto> Schedule([FromQuery] int months = DashboardCalculator.MaxMonths, CancellationToken ct = default) =>
        dashboard.GetScheduleAsync(months, ct);
}
