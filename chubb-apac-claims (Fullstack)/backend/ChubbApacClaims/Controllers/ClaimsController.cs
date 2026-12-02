using ChubbApacClaims.Dtos;
using ChubbApacClaims.Dtos.Request;
using ChubbApacClaims.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChubbApacClaims.Controllers
{
    [ApiController]
    [Route("api/claims")]
    public class ClaimsController(ClaimsWorkflowService workflow) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<List<ClaimDto>>> GetAll(CancellationToken ct)
            => Ok(await workflow.GetClaimsAsync(ct));

        [HttpPost]
        public async Task<ActionResult<ClaimDto>> SubmitFnol([FromBody] SubmitFnolRequest req, CancellationToken ct)
        {
            var created = await workflow.SubmitFnolAsync(req, ct);
            return CreatedAtAction(nameof(GetAll), new { id = created.Id }, created);
        }

        [HttpPatch("{id}/assign")]
        public async Task<ActionResult<ClaimDto>> Assign(string id, [FromBody] AssignRequest req, CancellationToken ct)
        {
            var updated = await workflow.AssignClaimAsync(id, req, ct);
            return updated is null ? NotFound() : Ok(updated);
        }

        [HttpPost("{id}/rfi")]
        public async Task<ActionResult<ClaimDto>> IssueRfi(string id, [FromBody] IssueRfiRequest req, CancellationToken ct)
        {
            var updated = await workflow.IssueRfiAsync(id, req, ct);
            return updated is null ? NotFound() : Ok(updated);
        }

        [HttpPost("{id}/rfi/fulfill")]
        public async Task<ActionResult<ClaimDto>> FulfillRfi(string id, [FromBody] FulfillRfiRequest req, CancellationToken ct)
        {
            var updated = await workflow.FulfillRfiAsync(id, req, ct);
            return updated is null ? NotFound() : Ok(updated);
        }

        [HttpPost("{id}/decision")]
        public async Task<ActionResult<ClaimDto>> Decide(string id, [FromBody] DecideClaimRequest req, CancellationToken ct)
        {
            try
            {
                var updated = await workflow.DecideClaimAsync(id, req, ct);
                return updated is null ? NotFound() : Ok(updated);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [HttpGet("events")]
        public async Task<ActionResult<List<KafkaEventDto>>> GetEvents(CancellationToken ct)
            => Ok(await workflow.GetEventsAsync(ct));

        [HttpDelete("events")]
        public async Task<IActionResult> ClearEvents(CancellationToken ct)
        {
            await workflow.ClearEventsAsync(ct);
            return NoContent();
        }
    }
}

