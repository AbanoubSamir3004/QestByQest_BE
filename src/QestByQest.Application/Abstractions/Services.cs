using QestByQest.Application.Auth;
using QestByQest.Application.Commitments;
using QestByQest.Application.Dashboard;
using QestByQest.Application.Settings;
using QestByQest.Domain.Enums;

namespace QestByQest.Application.Abstractions;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<AuthResponse> GoogleLoginAsync(GoogleLoginRequest request, CancellationToken ct);
    Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct);
    Task LogoutAsync(RefreshRequest request, CancellationToken ct);
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct);
    Task<AuthResponse> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct);
    Task<UserDto> GetUserAsync(Guid userId, CancellationToken ct);
    Task DeleteAccountAsync(Guid userId, DeleteAccountRequest request, CancellationToken ct);
}

public interface ICommitmentService
{
    Task<IReadOnlyList<CommitmentDto>> ListAsync(CommitmentCategory? category, CommitmentStatus? status, CancellationToken ct);
    Task<CommitmentDto> GetAsync(Guid id, CancellationToken ct);
    Task<CommitmentDto> CreateAsync(CommitmentRequest request, CancellationToken ct);
    Task<CommitmentDto> UpdateAsync(Guid id, CommitmentRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}

public interface IPaymentService
{
    Task<IReadOnlyList<PaymentDto>> ListAsync(Guid commitmentId, CancellationToken ct);
    Task<CommitmentDto> PayAsync(Guid commitmentId, PayRequest request, CancellationToken ct);
    Task<CommitmentDto> UndoAsync(Guid commitmentId, string period, CancellationToken ct);
}

public interface IDashboardService
{
    Task<SummaryDto> GetSummaryAsync(CancellationToken ct);
    Task<ScheduleDto> GetScheduleAsync(int months, CancellationToken ct);
}

public interface ISettingsService
{
    Task<SettingsDto> GetAsync(CancellationToken ct);
    Task<SettingsDto> UpdateAsync(SettingsDto request, CancellationToken ct);
}
