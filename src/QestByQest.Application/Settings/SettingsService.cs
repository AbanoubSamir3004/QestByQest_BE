using FluentValidation;
using QestByQest.Application.Abstractions;
using QestByQest.Domain.Entities;
using QestByQest.Domain.Enums;

namespace QestByQest.Application.Settings;

public record SettingsDto(
    string Currency,
    string Language,
    ThemePreference Theme,
    string AccentColor,
    decimal? MonthlyIncome,
    int ReminderDaysBefore,
    bool NotificationsEnabled);

public class SettingsValidator : AbstractValidator<SettingsDto>
{
    public static readonly string[] Currencies =
        ["EGP", "SAR", "AED", "KWD", "QAR", "BHD", "OMR", "JOD", "USD", "EUR", "GBP"];

    public SettingsValidator()
    {
        RuleFor(x => x.Currency).Must(c => Currencies.Contains(c)).WithMessage("Unsupported currency.");
        RuleFor(x => x.Language).Must(l => l is "ar" or "en").WithMessage("Unsupported language.");
        RuleFor(x => x.Theme).IsInEnum();
        RuleFor(x => x.AccentColor).NotEmpty().Matches("^#[0-9A-Fa-f]{6}$");
        RuleFor(x => x.MonthlyIncome)
            .Must(v => v is null or (>= 0 and <= 1_000_000_000m))
            .WithMessage("Monthly income is out of range.");
        RuleFor(x => x.ReminderDaysBefore).InclusiveBetween(0, 14);
    }
}

public class SettingsService(
    ISettingsRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IValidator<SettingsDto> validator) : ISettingsService
{
    public async Task<SettingsDto> GetAsync(CancellationToken ct) =>
        ToDto(await repository.FindAsync(currentUser.UserId, ct) ?? new UserSettings());

    public async Task<SettingsDto> UpdateAsync(SettingsDto request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var settings = await repository.FindAsync(currentUser.UserId, ct);
        if (settings is null)
        {
            settings = new UserSettings { UserId = currentUser.UserId };
            repository.Add(settings);
        }

        settings.Currency = request.Currency;
        settings.Language = request.Language;
        settings.Theme = request.Theme;
        settings.AccentColor = request.AccentColor.ToUpperInvariant();
        settings.MonthlyIncome = request.MonthlyIncome is > 0 ? request.MonthlyIncome : null;
        settings.ReminderDaysBefore = request.ReminderDaysBefore;
        settings.NotificationsEnabled = request.NotificationsEnabled;

        await unitOfWork.SaveChangesAsync(ct);
        return ToDto(settings);
    }

    private static SettingsDto ToDto(UserSettings s) => new(
        s.Currency, s.Language, s.Theme, s.AccentColor, s.MonthlyIncome,
        s.ReminderDaysBefore, s.NotificationsEnabled);
}
