using Identity.Domain.Otp;

namespace Identity.Infrastructure.Persistence.Audit;

public sealed class SecurityAuditRecord
{
    public Guid Id { get; set; }

    public string EventName { get; set; } = null!;

    public DateTimeOffset OccurredAt { get; set; }

    public Guid? ChallengeId { get; set; }

    public Guid? UserId { get; set; }

    public OtpPurpose? Purpose { get; set; }

    public string Result { get; set; } = null!;

    public string? CorrelationId { get; set; }
}
