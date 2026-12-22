using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using QestByQest.Application.Abstractions;
using QestByQest.Application.Auth;

namespace QestByQest.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController(IAuthService auth, ICurrentUserService currentUser) : ControllerBase
{
    public const string RateLimitPolicy = "auth";

    [HttpPost("register"), AllowAnonymous, EnableRateLimiting(RateLimitPolicy)]
    public Task<AuthResponse> Register(RegisterRequest request, CancellationToken ct) =>
        auth.RegisterAsync(request, ct);

    [HttpPost("login"), AllowAnonymous, EnableRateLimiting(RateLimitPolicy)]
    public Task<AuthResponse> Login(LoginRequest request, CancellationToken ct) =>
        auth.LoginAsync(request, ct);

    [HttpPost("google"), AllowAnonymous, EnableRateLimiting(RateLimitPolicy)]
    public Task<AuthResponse> Google(GoogleLoginRequest request, CancellationToken ct) =>
        auth.GoogleLoginAsync(request, ct);

    [HttpPost("refresh"), AllowAnonymous]
    public Task<AuthResponse> Refresh(RefreshRequest request, CancellationToken ct) =>
        auth.RefreshAsync(request, ct);

    [HttpPost("logout"), AllowAnonymous]
    public async Task<IActionResult> Logout(RefreshRequest request, CancellationToken ct)
    {
        await auth.LogoutAsync(request, ct);
        return NoContent();
    }

    [HttpPost("forgot-password"), AllowAnonymous, EnableRateLimiting(RateLimitPolicy)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
    {
        await auth.ForgotPasswordAsync(request, ct);
        return NoContent();
    }

    [HttpPost("reset-password"), AllowAnonymous, EnableRateLimiting(RateLimitPolicy)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    {
        await auth.ResetPasswordAsync(request, ct);
        return NoContent();
    }

    [HttpPost("change-password"), EnableRateLimiting(RateLimitPolicy)]
    public Task<AuthResponse> ChangePassword(ChangePasswordRequest request, CancellationToken ct) =>
        auth.ChangePasswordAsync(currentUser.UserId, request, ct);

    [HttpGet("me")]
    public Task<UserDto> Me(CancellationToken ct) => auth.GetUserAsync(currentUser.UserId, ct);

    [HttpDelete("account"), EnableRateLimiting(RateLimitPolicy)]
    public async Task<IActionResult> DeleteAccount(DeleteAccountRequest request, CancellationToken ct)
    {
        await auth.DeleteAccountAsync(currentUser.UserId, request, ct);
        return NoContent();
    }
}
