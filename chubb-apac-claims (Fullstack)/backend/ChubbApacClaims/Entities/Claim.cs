using ChubbApacClaims.Data.Enums;

namespace ChubbApacClaims.Entities
{
    public class Claim
    {
        public string Id { get; set; } = default!;
        public string PolicyNumber { get; set; } = default!;
        public string ClaimantName { get; set; } = default!;
        public ApacMarket Market { get; set; }
        public ClaimLine Line { get; set; }
        public ClaimStatus Status { get; set; }
        public DateOnly IncidentDate { get; set; }
        public string Location { get; set; } = default!;
        public string Description { get; set; } = default!;
        public decimal EstimatedAmountLocal { get; set; }
        public int FraudScore { get; set; }
        public string? AssigneeId { get; set; }
        public DateTimeOffset SlaDueAt { get; set; }
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

        public List<ClaimRfi> Rfis { get; set; } = [];

        public ClaimRfi? OpenRfi => Rfis.FirstOrDefault(r => r.IsOpen);

        public void AssignTo(string assigneeId, DateTimeOffset now)
        {
            AssigneeId = assigneeId;
            if (Status is ClaimStatus.SUBMITTED or ClaimStatus.TRIAGE)
            {
                Status = ClaimStatus.UNDER_ASSESSMENT;
            }
            UpdatedAt = now;
        }

        public ClaimRfi IssueRfi(string prompt, DateTimeOffset now)
        {
            foreach (var existing in Rfis.Where(r => r.IsOpen))
            {
                existing.CloseWithoutFulfillment();
            }

            var rfi = new ClaimRfi
            {
                RfiId = $"RFI-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                ClaimId = Id,
                Prompt = prompt.Trim(),
                IsOpen = true,
                RequestedAt = now
            };

            Rfis.Add(rfi);
            Status = ClaimStatus.RFI_PENDING;
            UpdatedAt = now;
            return rfi;
        }

        public ClaimRfi? FulfillOpenRfi(string response, DateTimeOffset now)
        {
            var open = OpenRfi;
            if (open is not null)
            {
                open.Fulfill(response, now);
            }

            Status = ClaimStatus.UNDER_ASSESSMENT;
            UpdatedAt = now;
            return open;
        }

        public void Decide(ClaimStatus decision, DateTimeOffset now)
        {
            if (decision is not (ClaimStatus.SETTLED or ClaimStatus.REJECTED))
            {
                throw new ArgumentException("Decision must be SETTLED or REJECTED.", nameof(decision));
            }

            if (Status is ClaimStatus.SETTLED or ClaimStatus.REJECTED)
            {
                throw new InvalidOperationException($"Claim {Id} is already finalized with status {Status}.");
            }

            foreach (var existing in Rfis.Where(r => r.IsOpen))
            {
                existing.CloseWithoutFulfillment();
            }

            Status = decision;
            UpdatedAt = now;
        }
    }
}
