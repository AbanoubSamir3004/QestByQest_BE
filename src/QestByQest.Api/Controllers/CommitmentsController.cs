using Microsoft.AspNetCore.Mvc;
using QestByQest.Application.Abstractions;
using QestByQest.Application.Commitments;
using QestByQest.Domain.Enums;

namespace QestByQest.Api.Controllers;

[ApiController]
[Route("api/v1/commitments")]
public class CommitmentsController(ICommitmentService commitments, IPaymentService payments) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<CommitmentDto>> List(
        [FromQuery] CommitmentCategory? category, [FromQuery] CommitmentStatus? status, CancellationToken ct) =>
        commitments.ListAsync(category, status, ct);

    [HttpGet("{id:guid}")]
    public Task<CommitmentDto> Get(Guid id, CancellationToken ct) => commitments.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<CommitmentDto>> Create(CommitmentRequest request, CancellationToken ct)
    {
        var created = await commitments.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public Task<CommitmentDto> Update(Guid id, CommitmentRequest request, CancellationToken ct) =>
        commitments.UpdateAsync(id, request, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await commitments.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/payments")]
    public Task<IReadOnlyList<PaymentDto>> Payments(Guid id, CancellationToken ct) => payments.ListAsync(id, ct);

    [HttpPost("{id:guid}/payments")]
    public Task<CommitmentDto> Pay(Guid id, PayRequest request, CancellationToken ct) =>
        payments.PayAsync(id, request, ct);

    [HttpDelete("{id:guid}/payments/{period}")]
    public Task<CommitmentDto> UndoPayment(Guid id, string period, CancellationToken ct) =>
        payments.UndoAsync(id, period, ct);
}
