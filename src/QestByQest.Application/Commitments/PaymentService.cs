using System.Globalization;
using QestByQest.Application.Abstractions;
using QestByQest.Application.Common;
using QestByQest.Domain.Entities;

namespace QestByQest.Application.Commitments;

public class PaymentService(
    ICommitmentRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock) : IPaymentService
{
    public async Task<IReadOnlyList<PaymentDto>> ListAsync(Guid commitmentId, CancellationToken ct)
    {
        var commitment = await FindAsync(commitmentId, ct);
        return commitment.Payments
            .OrderByDescending(p => p.Period)
            .Select(p => new PaymentDto(Format(p.Period), p.Amount, p.PaidAtUtc))
            .ToList();
    }

    public async Task<CommitmentDto> PayAsync(Guid commitmentId, PayRequest request, CancellationToken ct)
    {
        var today = clock.Today;
        var commitment = await FindAsync(commitmentId, ct);

        // With no explicit period, pay the earliest month that is still due.
        var period = request.Period is null
            ? CommitmentCalculator.NextDueDate(commitment, today) is { } due
                ? CommitmentCalculator.MonthOf(due)
                : throw new BusinessRuleException("nothing_to_pay", "There is nothing left to pay.")
            : Parse(request.Period);

        if (!CommitmentCalculator.CoversMonth(commitment, period))
            throw new BusinessRuleException("period_out_of_range", "This month is not part of the commitment.");
        if (period < CommitmentCalculator.MonthOf(today))
            throw new BusinessRuleException("period_already_closed", "Past months already count as paid.");
        if (CommitmentCalculator.IsConfirmed(commitment, period))
            throw new ConflictException("already_paid", "This month is already marked as paid.");

        var payment = new Payment
        {
            CommitmentId = commitment.Id,
            Period = period,
            Amount = commitment.MonthlyAmount,
            PaidAtUtc = clock.UtcNow
        };
        repository.AddPayment(payment);
        if (!commitment.Payments.Contains(payment)) commitment.Payments.Add(payment);
        await unitOfWork.SaveChangesAsync(ct);
        return CommitmentCalculator.ToDto(commitment, today);
    }

    public async Task<CommitmentDto> UndoAsync(Guid commitmentId, string period, CancellationToken ct)
    {
        var month = Parse(period);
        var commitment = await FindAsync(commitmentId, ct);
        var payment = commitment.Payments.FirstOrDefault(p => p.Period == month)
            ?? throw new NotFoundException("payment_not_found", "No payment for this month.");

        commitment.Payments.Remove(payment);
        repository.RemovePayment(payment);
        await unitOfWork.SaveChangesAsync(ct);
        return CommitmentCalculator.ToDto(commitment, clock.Today);
    }

    private async Task<Commitment> FindAsync(Guid id, CancellationToken ct) =>
        await repository.FindAsync(currentUser.UserId, id, ct) ?? throw new NotFoundException();

    private static string Format(DateOnly period) => period.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    private static DateOnly Parse(string period) =>
        DateOnly.TryParseExact(period, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month)
            ? month
            : throw new BusinessRuleException("invalid_period", "Period must be in yyyy-MM format.");
}
