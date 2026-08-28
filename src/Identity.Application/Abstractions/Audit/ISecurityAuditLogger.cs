using Identity.Domain.Otp;

namespace Identity.Application.Abstractions.Audit;

public sealed record SecurityAuditEvent(
    string EventName,
    DateTimeOffset OccurredAt,
    Guid? ChallengeId,
    Guid? UserId,
    OtpPurpose? Purpose,
    string Result,
    string? CorrelationId);

public interface ISecurityAuditLogger
{
    Task WriteAsync(SecurityAuditEvent auditEvent, CancellationToken cancellationToken);
}
