using QestByQest.Domain.Entities;

namespace QestByQest.Application.Abstractions;

/// <summary>Every query is scoped to a user id; there is no unscoped read.</summary>
public interface ICommitmentRepository
{
    Task<List<Commitment>> ListAsync(Guid userId, CancellationToken ct);
    Task<Commitment?> FindAsync(Guid userId, Guid id, CancellationToken ct);
    void Add(Commitment commitment);
    void AddPayment(Payment payment);
    void RemovePayment(Payment payment);
}

public interface ISettingsRepository
{
    Task<UserSettings?> FindAsync(Guid userId, CancellationToken ct);
    void Add(UserSettings settings);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}
