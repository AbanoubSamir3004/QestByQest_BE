using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QestByQest.Application.Abstractions;
using QestByQest.Application.Auth;
using QestByQest.Application.Common;
using QestByQest.Domain.Entities;
using QestByQest.Infrastructure.Options;
using QestByQest.Infrastructure.Persistence;

namespace QestByQest.Infrastructure.Identity;

public class AuthService(
    UserManager<AppUser> users,
    AppDbContext db,
    ITokenService tokens,
    IGoogleTokenValidator google,
    IEmailSender emailSender,
    IDateTimeProvider clock,
    IOptions<JwtOptions> jwtOptions,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator,
    IValidator<ResetPasswordRequest> resetValidator,
    IValidator<ChangePasswordRequest> changeValidator,
    ILogger<AuthService> logger) : IAuthService
{
    private const string GoogleProvider = "Google";
    private const string ResetPurpose = "ResetPassword";

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        await registerValidator.ValidateAndThrowAsync(request, ct);
        var email = request.Email.Trim();
        if (await users.FindByEmailAsync(email) is not null)
            throw new ConflictException("email_taken", "An account with this email already exists.");

        var user = NewUser(email, request.FullName);
        Ensure(await users.CreateAsync(user, request.Password));
        db.UserSettings.Add(new UserSettings { UserId = user.Id });
        return await IssueAsync(user, ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);
        var user = await users.FindByEmailAsync(request.Email.Trim()) ?? throw InvalidCredentials();
        await CheckPasswordAsync(user, request.Password);
        return await IssueAsync(user, ct);
    }

    public async Task<AuthResponse> GoogleLoginAsync(GoogleLoginRequest request, CancellationToken ct)
    {
        var info = await google.ValidateAsync(request.IdToken ?? string.Empty, ct);
        if (info is not { EmailVerified: true })
            throw new AuthFailedException("invalid_google_token", "Google sign-in failed.");

        var user = await users.FindByLoginAsync(GoogleProvider, info.Subject);
        if (user is not null) return await IssueAsync(user, ct);

        user = await users.FindByEmailAsync(info.Email);
        if (user is null)
        {
            user = NewUser(info.Email, info.Name);
            user.EmailConfirmed = true;
            Ensure(await users.CreateAsync(user));
            db.UserSettings.Add(new UserSettings { UserId = user.Id });
        }
        else if (!user.EmailConfirmed)
        {
            // Nobody ever proved ownership of this address, so whoever set the password may not
            // be its owner. Google just did prove it: drop the old password and sessions.
            if (await users.HasPasswordAsync(user)) Ensure(await users.RemovePasswordAsync(user));
            await RevokeAllAsync(user.Id, ct);
            user.EmailConfirmed = true;
            Ensure(await users.UpdateAsync(user));
        }

        Ensure(await users.AddLoginAsync(user, new UserLoginInfo(GoogleProvider, info.Subject, GoogleProvider)));
        return await IssueAsync(user, ct);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct)
    {
        var token = await FindTokenAsync(request.RefreshToken, ct) ?? throw InvalidRefreshToken();

        if (token.RevokedAtUtc is not null)
        {
            // A rotated token being replayed means it leaked: end every session.
            if (token.ReplacedByHash is not null)
            {
                logger.LogWarning("Refresh token reuse detected for user {UserId}.", token.UserId);
                await RevokeAllAsync(token.UserId, ct);
                await db.SaveChangesAsync(ct);
            }
            throw InvalidRefreshToken();
        }
        if (!token.IsActive(clock.UtcNow)) throw InvalidRefreshToken();

        var user = await users.FindByIdAsync(token.UserId.ToString()) ?? throw InvalidRefreshToken();
        try
        {
            return await IssueAsync(user, ct, replaced: token);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw InvalidRefreshToken();
        }
    }

    public async Task LogoutAsync(RefreshRequest request, CancellationToken ct)
    {
        var token = await FindTokenAsync(request.RefreshToken, ct);
        if (token is null || token.RevokedAtUtc is not null) return;
        token.RevokedAtUtc = clock.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync((request.Email ?? string.Empty).Trim());
        if (user is null) return; // Same response either way, so accounts cannot be probed.

        var code = await users.GenerateUserTokenAsync(user, TokenOptions.DefaultEmailProvider, ResetPurpose);
        var language = await db.UserSettings.Where(x => x.UserId == user.Id)
            .Select(x => x.Language).FirstOrDefaultAsync(ct) ?? "ar";
        try
        {
            await emailSender.SendPasswordResetCodeAsync(user.Email!, code, language, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to send the password reset email.");
        }
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        await resetValidator.ValidateAndThrowAsync(request, ct);
        var invalid = new BusinessRuleException("invalid_code", "The code is invalid or expired.");

        var user = await users.FindByEmailAsync(request.Email.Trim()) ?? throw invalid;
        if (await users.IsLockedOutAsync(user)) throw invalid;
        if (!await users.VerifyUserTokenAsync(user, TokenOptions.DefaultEmailProvider, ResetPurpose, request.Code.Trim()))
        {
            await users.AccessFailedAsync(user);
            throw invalid;
        }

        var resetToken = await users.GeneratePasswordResetTokenAsync(user);
        Ensure(await users.ResetPasswordAsync(user, resetToken, request.NewPassword));
        user.EmailConfirmed = true;
        user.AccessFailedCount = 0;
        Ensure(await users.UpdateAsync(user));
        await RevokeAllAsync(user.Id, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task<AuthResponse> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct)
    {
        await changeValidator.ValidateAndThrowAsync(request, ct);
        var user = await FindUserAsync(userId);

        if (await users.HasPasswordAsync(user))
        {
            await CheckPasswordAsync(user, request.CurrentPassword ?? string.Empty, "wrong_password");
            Ensure(await users.ChangePasswordAsync(user, request.CurrentPassword!, request.NewPassword));
        }
        else
        {
            Ensure(await users.AddPasswordAsync(user, request.NewPassword));
        }

        await RevokeAllAsync(user.Id, ct);
        return await IssueAsync(user, ct);
    }

    public async Task<UserDto> GetUserAsync(Guid userId, CancellationToken ct) =>
        await ToDtoAsync(await FindUserAsync(userId));

    public async Task DeleteAccountAsync(Guid userId, DeleteAccountRequest request, CancellationToken ct)
    {
        var user = await FindUserAsync(userId);
        if (await users.HasPasswordAsync(user))
            await CheckPasswordAsync(user, request.Password ?? string.Empty, "wrong_password");

        // Database cascades remove commitments, payments, settings and tokens.
        Ensure(await users.DeleteAsync(user));
    }

    private AppUser NewUser(string email, string fullName) => new()
    {
        Id = Guid.NewGuid(),
        UserName = email,
        Email = email,
        FullName = fullName.Trim() is { Length: > 100 } name ? name[..100] : fullName.Trim(),
        CreatedAtUtc = clock.UtcNow
    };

    private async Task CheckPasswordAsync(AppUser user, string password, string failureCode = "invalid_credentials")
    {
        if (await users.IsLockedOutAsync(user))
            throw new AuthFailedException("locked_out", "Too many attempts. Try again later.");

        if (!await users.CheckPasswordAsync(user, password))
        {
            await users.AccessFailedAsync(user);
            // A wrong password on a signed-in screen must not look like an expired session.
            throw failureCode == "invalid_credentials"
                ? InvalidCredentials()
                : new BusinessRuleException(failureCode, "The password is incorrect.");
        }
        await users.ResetAccessFailedCountAsync(user);
    }

    private async Task<AppUser> FindUserAsync(Guid userId) =>
        await users.FindByIdAsync(userId.ToString())
        ?? throw new AuthFailedException("invalid_session", "The session is no longer valid.");

    private async Task<RefreshToken?> FindTokenAsync(string? raw, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var hash = tokens.HashRefreshToken(raw);
        return await db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
    }

    private async Task RevokeAllAsync(Guid userId, CancellationToken ct)
    {
        var active = await db.RefreshTokens.Where(x => x.UserId == userId && x.RevokedAtUtc == null).ToListAsync(ct);
        foreach (var token in active) token.RevokedAtUtc = clock.UtcNow;
    }

    private async Task<AuthResponse> IssueAsync(AppUser user, CancellationToken ct, RefreshToken? replaced = null)
    {
        var raw = tokens.CreateRefreshToken();
        var hash = tokens.HashRefreshToken(raw);
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = hash,
            ExpiresAtUtc = clock.UtcNow.AddDays(jwtOptions.Value.RefreshTokenDays)
        });
        if (replaced is not null)
        {
            replaced.RevokedAtUtc = clock.UtcNow;
            replaced.ReplacedByHash = hash;
        }
        await db.SaveChangesAsync(ct);

        var access = tokens.CreateAccessToken(user);
        return new AuthResponse(access.Value, access.ExpiresAtUtc, raw, await ToDtoAsync(user));
    }

    private async Task<UserDto> ToDtoAsync(AppUser user) =>
        new(user.Id, user.FullName, user.Email!, await users.HasPasswordAsync(user));

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new BusinessRuleException("identity_error", string.Join(" ", result.Errors.Select(e => e.Description)));
    }

    private static AuthFailedException InvalidCredentials() =>
        new("invalid_credentials", "Incorrect email or password.");

    private static AuthFailedException InvalidRefreshToken() =>
        new("invalid_refresh_token", "The session is no longer valid.");
}
