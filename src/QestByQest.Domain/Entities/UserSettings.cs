using QestByQest.Domain.Common;
using QestByQest.Domain.Enums;

namespace QestByQest.Domain.Entities;

public class UserSettings : AuditableEntity
{
    public Guid UserId { get; set; }
    public string Currency { get; set; } = "EGP";
    public string Language { get; set; } = "ar";
    public ThemePreference Theme { get; set; } = ThemePreference.System;
    public string AccentColor { get; set; } = "#6C4CF1";
    public decimal? MonthlyIncome { get; set; }
    public int ReminderDaysBefore { get; set; } = 2;
    public bool NotificationsEnabled { get; set; } = true;
}
