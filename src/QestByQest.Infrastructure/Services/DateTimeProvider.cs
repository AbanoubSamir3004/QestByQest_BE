using Microsoft.Extensions.Options;
using QestByQest.Application.Abstractions;
using QestByQest.Infrastructure.Options;

namespace QestByQest.Infrastructure.Services;

public class DateTimeProvider(IOptions<AppTimeOptions> options) : IDateTimeProvider
{
    private readonly TimeZoneInfo _zone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);

    public DateTime UtcNow => DateTime.UtcNow;

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, _zone));
}
