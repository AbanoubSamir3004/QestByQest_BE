using QestByQest.Domain.Common;
using QestByQest.Domain.Enums;

namespace QestByQest.Domain.Entities;

/// <summary>A monthly commitment: an installment, loan, rent, gam'eya, etc.</summary>
public class Commitment : AuditableEntity
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public CommitmentCategory Category { get; set; }
    public string? Provider { get; set; }
    public decimal MonthlyAmount { get; set; }

    /// <summary>Null when the commitment is open ended (e.g. rent with no end date).</summary>
    public int? TotalMonths { get; set; }
    public bool IsOpenEnded { get; set; }

    /// <summary>First month of payment. Only year and month are significant.</summary>
    public DateOnly StartDate { get; set; }
    public int DueDay { get; set; } = 1;
    public decimal? OriginalTotalPrice { get; set; }

    /// <summary>Month in which the user receives the gam'eya money.</summary>
    public DateOnly? PayoutMonth { get; set; }
    public string? Notes { get; set; }
    public bool IsDeleted { get; set; }

    public List<Payment> Payments { get; set; } = [];
}
