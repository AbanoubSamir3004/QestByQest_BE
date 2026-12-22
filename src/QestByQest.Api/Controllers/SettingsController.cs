using Microsoft.AspNetCore.Mvc;
using QestByQest.Application.Abstractions;
using QestByQest.Application.Settings;

namespace QestByQest.Api.Controllers;

[ApiController]
[Route("api/v1/settings")]
public class SettingsController(ISettingsService settings) : ControllerBase
{
    [HttpGet]
    public Task<SettingsDto> Get(CancellationToken ct) => settings.GetAsync(ct);

    [HttpPut]
    public Task<SettingsDto> Update(SettingsDto request, CancellationToken ct) => settings.UpdateAsync(request, ct);
}
