namespace ChubbApacClaims.Entities
{
    public class ClaimRfi
    {
        public string RfiId { get; set; } = default!;
        public string ClaimId { get; set; } = default!;
        public string Prompt { get; set; } = default!;
        public string? Response { get; set; }
        public bool IsOpen { get; set; } = true;
        public DateTimeOffset RequestedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? FulfilledAt { get; set; }

        public void Fulfill(string response, DateTimeOffset now)
        {
            Response = response.Trim();
            IsOpen = false;
            FulfilledAt = now;
        }

        public void CloseWithoutFulfillment()
        {
            IsOpen = false;
        }
    }
}
