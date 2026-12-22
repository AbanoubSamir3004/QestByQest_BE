using FluentValidation;
using QestByQest.Application.Abstractions;
using QestByQest.Application.Common;
using QestByQest.Domain.Entities;
using QestByQest.Domain.Enums;

namespace QestByQest.Application.Commitments;

public class CommitmentService(
    ICommitmentRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeProvider clock,
    IValidator<CommitmentRequest> validator) : ICommitmentService
{
    public async Task<IReadOnlyList<CommitmentDto>> ListAsync(
        CommitmentCategory? category, CommitmentStatus? status, CancellationToken ct)
    {
        var today = clock.Today;
        var items = await repository.ListAsync(currentUser.UserId, ct);
        return items
            .Where(c => category is null || c.Category == category)
            .Select(c => CommitmentCalculator.ToDto(c, today))
            .Where(d => status is null || d.Status == status)
            .OrderBy(d => d.Status == CommitmentStatus.Completed)
            .ThenBy(d => d.NextDueDate ?? DateOnly.MaxValue)
            .ThenBy(d => d.Name)
            .ToList();
    }

    public async Task<CommitmentDto> GetAsync(Guid id, CancellationToken ct) =>
        CommitmentCalculator.ToDto(await FindAsync(id, ct), clock.Today);

    public async Task<CommitmentDto> CreateAsync(CommitmentRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var commitment = new Commitment { UserId = currentUser.UserId };
        Apply(commitment, request, clock.Today);
        repository.Add(commitment);
        await unitOfWork.SaveChangesAsync(ct);
        return CommitmentCalculator.ToDto(commitment, clock.Today);
    }

    public async Task<CommitmentDto> UpdateAsync(Guid id, CommitmentRequest request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var commitment = await FindAsync(id, ct);
        Apply(commitment, request, clock.Today);
        await unitOfWork.SaveChangesAsync(ct);
        return CommitmentCalculator.ToDto(commitment, clock.Today);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var commitment = await FindAsync(id, ct);
        commitment.IsDeleted = true;
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<Commitment> FindAsync(Guid id, CancellationToken ct) =>
        await repository.FindAsync(currentUser.UserId, id, ct) ?? throw new NotFoundException();

    public static void Apply(Commitment c, CommitmentRequest r, DateOnly today)
    {
        var currentMonth = CommitmentCalculator.MonthOf(today);

        c.Name = r.Name.Trim();
        c.Category = r.Category;
        c.Provider = string.IsNullOrWhiteSpace(r.Provider) ? null : r.Provider.Trim();
        c.MonthlyAmount = r.MonthlyAmount;
        c.DueDay = r.DueDay;
        c.OriginalTotalPrice = r.OriginalTotalPrice;
        c.PayoutMonth = r.Category == CommitmentCategory.Gameya && r.PayoutMonth is { } payout
            ? CommitmentCalculator.MonthOf(payout)
            : null;
        c.Notes = string.IsNullOrWhiteSpace(r.Notes) ? null : r.Notes.Trim();
        c.IsOpenEnded = r.IsOpenEnded;

        if (r.IsOpenEnded)
        {
            c.TotalMonths = null;
            c.StartDate = CommitmentCalculator.MonthOf(r.StartDate ?? today);
        }
        else if (r.RemainingMonths is { } remaining)
        {
            var total = r.TotalMonths ?? remaining;
            // Confirmed current/future months are already excluded from "remaining", so count them back.
            var confirmed = c.Payments.Count(p => p.Period >= currentMonth);
            var elapsed = Math.Max(0, total - remaining - confirmed);
            c.TotalMonths = total;
            c.StartDate = currentMonth.AddMonths(-elapsed);
        }
        else
        {
            c.TotalMonths = r.TotalMonths;
            c.StartDate = CommitmentCalculator.MonthOf(r.StartDate!.Value);
        }
    }
}
