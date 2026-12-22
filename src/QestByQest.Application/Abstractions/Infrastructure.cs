using QestByQest.Domain.Entities;

namespace QestByQest.Application.Abstractions;

public interface ICurrentUserService
{
    Guid UserId { get; }
}

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }

    /// <summary>Today in the application's business time zone.</summary>
    DateOnly Today { get; }
}

public record AccessToken(string Value, DateTime ExpiresAtUtc);

public interface ITokenService
{
    AccessToken CreateAccessToken(AppUser user);
    string CreateRefreshToken();
    string HashRefreshToken(string token);
}

public record GoogleUser(string Subject, string Email, bool EmailVerified, string Name);

public interface IGoogleTokenValidator
{
    Task<GoogleUser?> ValidateAsync(string idToken, CancellationToken ct);
}

public interface IEmailSender
{
    Task SendPasswordResetCodeAsync(string email, string code, string language, CancellationToken ct);
}
