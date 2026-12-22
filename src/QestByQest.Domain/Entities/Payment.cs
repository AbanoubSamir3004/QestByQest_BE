using QestByQest.Domain.Common;

namespace QestByQest.Domain.Entities;

/// <summary>The user's confirmation that one month of a commitment was paid.</summary>
public class Payment : AuditableEntity
{
    public Guid CommitmentId { get; set; }
    public Commitment? Commitment { get; set; }

    /// <summary>Always the first day of the month being paid.</summary>
    public DateOnly Period { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaidAtUtc { get; set; }
}
