
using ChubbApacClaims.Domain.Common;

namespace ChubbApacClaims.Domain.Claims
{
    public sealed class Claim
    {
        private readonly List<StatusHistoryEntry> _history = [];
        private readonly List<InfoItem> _infoItems = [];

        private Claim() { }

        public Guid Id { get; private set; }
        public string ClaimNumber { get; private set; } = string.Empty;
        public string MarketCode { get; private set; } = string.Empty;
        public LineOfBusiness LineOfBusiness { get; private set; }
        public string PolicyNumber { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public ClaimStatus Status { get; private set; }
        public string? AssigneeId { get; private set; }
        public Money EstimatedReserve { get; private set; } = new(0m, "SGD");
        public Money? ApprovedAmount { get; private set; }
        public string? DecisionReason { get; private set; }
        public int Version { get; private set; }
        public DateTimeOffset CreatedAt { get; private set; }
        public DateTimeOffset UpdatedAt { get; private set; }

        public IReadOnlyList<StatusHistoryEntry> History => _history;
        public IReadOnlyList<InfoItem> InfoItems => _infoItems;

        public static Claim Submit(
            string marketCode,
            LineOfBusiness lineOfBusiness,
            string policyNumber,
            string description,
            Money initialReserve,
            string actorId,
            DateTimeOffset now)
        {
            var reserve = initialReserve.EnsurePositiveOrZero();
            var claim = new Claim
            {
                Id = Guid.NewGuid(),
                ClaimNumber = $"CLM-{marketCode.ToUpperInvariant()}-{now:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
                MarketCode = marketCode.ToUpperInvariant(),
                LineOfBusiness = lineOfBusiness,
                PolicyNumber = policyNumber.Trim(),
                Description = description.Trim(),
                Status = ClaimStatus.Submitted,
                EstimatedReserve = reserve,
                Version = 1,
                CreatedAt = now,
                UpdatedAt = now
            };

            claim._history.Add(new StatusHistoryEntry(
                null, ClaimStatus.Submitted, actorId, "Claimant", "Claim submitted", now));

            return claim;
        }

        public void EnsureVersion(int expectedVersion)
        {
            if (Version != expectedVersion)
                throw new ConcurrencyException($"Version mismatch: expected {expectedVersion}, current {Version}.");
        }

        public void PickUp(string officerId, Money? updatedReserve, DateTimeOffset now)
        {
            EnsureNotTerminal();
            if (Status != ClaimStatus.Submitted && Status != ClaimStatus.UnderReview)
                throw new DomainException($"Cannot pick up claim in status {Status}.");

            var previousStatus = Status;
            AssigneeId = officerId;
            if (updatedReserve is not null)
                EstimatedReserve = updatedReserve.EnsurePositiveOrZero();

            Status = ClaimStatus.UnderReview;
            BumpVersion(now);
            _history.Add(new StatusHistoryEntry(
                previousStatus, ClaimStatus.UnderReview, officerId, "ClaimsOfficer", "Assigned and under review", now));
        }

        public void RequestAdditionalInfo(string officerId, string prompt, DateTimeOffset now)
        {
            EnsureNotTerminal();
            if (Status != ClaimStatus.UnderReview)
                throw new DomainException($"Additional info can only be requested when {ClaimStatus.UnderReview}.");

            _infoItems.Add(new InfoItem(Guid.NewGuid(), prompt.Trim(), now, null, null));
            Status = ClaimStatus.InfoRequested;
            BumpVersion(now);
            _history.Add(new StatusHistoryEntry(
                ClaimStatus.UnderReview, ClaimStatus.InfoRequested, officerId, "ClaimsOfficer", prompt.Trim(), now));
        }

        public void ProvideAdditionalInfo(string claimantId, Guid infoItemId, string response, DateTimeOffset now)
        {
            if (Status != ClaimStatus.InfoRequested)
                throw new DomainException($"Claim is not awaiting information (status: {Status}).");

            var index = _infoItems.FindIndex(x => x.Id == infoItemId);
            if (index < 0)
                throw new DomainException("Requested information item not found.");

            _infoItems[index] = _infoItems[index] with { Response = response.Trim(), RespondedAt = now };
            Status = ClaimStatus.UnderReview;
            BumpVersion(now);
            _history.Add(new StatusHistoryEntry(
                ClaimStatus.InfoRequested, ClaimStatus.UnderReview, claimantId, "Claimant", "Additional info provided", now));
        }

        public void Decide(string officerId, bool approve, Money? approvedAmount, string reason, DateTimeOffset now)
        {
            EnsureNotTerminal();
            if (Status != ClaimStatus.UnderReview)
                throw new DomainException($"Decision requires {ClaimStatus.UnderReview}; current status is {Status}.");

            DecisionReason = reason.Trim();
            if (approve)
            {
                if (approvedAmount is null || approvedAmount.Amount <= 0)
                    throw new DomainException("Approved settlement amount must be greater than zero.");

                var normalized = approvedAmount.EnsurePositiveOrZero();
                if (!string.Equals(normalized.CurrencyCode, EstimatedReserve.CurrencyCode, StringComparison.OrdinalIgnoreCase))
                    throw new DomainException("Approved amount currency must match claim reserve currency.");

                ApprovedAmount = normalized;
                Status = ClaimStatus.ApprovedForSettlement;
                BumpVersion(now);
                _history.Add(new StatusHistoryEntry(
                    ClaimStatus.UnderReview, ClaimStatus.ApprovedForSettlement, officerId, "ClaimsOfficer", reason, now));
            }
            else
            {
                EstimatedReserve = EstimatedReserve with { Amount = 0m };
                Status = ClaimStatus.Rejected;
                BumpVersion(now);
                _history.Add(new StatusHistoryEntry(
                    ClaimStatus.UnderReview, ClaimStatus.Rejected, officerId, "ClaimsOfficer", reason, now));
            }
        }

        public void MarkSettled(string officerId, DateTimeOffset now)
        {
            if (Status != ClaimStatus.ApprovedForSettlement)
                throw new DomainException($"Only {ClaimStatus.ApprovedForSettlement} claims can be marked settled.");

            EstimatedReserve = EstimatedReserve with { Amount = 0m };
            Status = ClaimStatus.Settled;
            BumpVersion(now);
            _history.Add(new StatusHistoryEntry(
                ClaimStatus.ApprovedForSettlement, ClaimStatus.Settled, officerId, "ClaimsOfficer", "Settlement completed", now));
        }

        private void EnsureNotTerminal()
        {
            if (Status is ClaimStatus.Rejected or ClaimStatus.Settled)
                throw new DomainException($"Claim is in terminal status {Status}.");
        }

        private void BumpVersion(DateTimeOffset now)
        {
            Version++;
            UpdatedAt = now;
        }
    }
}
