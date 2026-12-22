using Microsoft.EntityFrameworkCore;
using QestByQest.Application.Abstractions;
using QestByQest.Domain.Entities;

namespace QestByQest.Infrastructure.Persistence.Repositories;

public class CommitmentRepository(AppDbContext db) : ICommitmentRepository
{
    public Task<List<Commitment>> ListAsync(Guid userId, CancellationToken ct) =>
        db.Commitments.Include(x => x.Payments).Where(x => x.UserId == userId).ToListAsync(ct);

    public Task<Commitment?> FindAsync(Guid userId, Guid id, CancellationToken ct) =>
        db.Commitments.Include(x => x.Payments).FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, ct);

    public void Add(Commitment commitment) => db.Commitments.Add(commitment);
    public void AddPayment(Payment payment) => db.Payments.Add(payment);
    public void RemovePayment(Payment payment) => db.Payments.Remove(payment);
}

public class SettingsRepository(AppDbContext db) : ISettingsRepository
{
    public Task<UserSettings?> FindAsync(Guid userId, CancellationToken ct) =>
        db.UserSettings.FirstOrDefaultAsync(x => x.UserId == userId, ct);

    public void Add(UserSettings settings) => db.UserSettings.Add(settings);
}
