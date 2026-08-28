using Identity.Application.Abstractions.Audit;
namespace Identity.Infrastructure.Persistence.Audit;

public sealed class SecurityAuditLogger : ISecurityAuditLogger
{
    private readonly Persistence.AppDbContext _db;

    public SecurityAuditLogger(Persistence.AppDbContext db)
    {
        _db = db;
    }

    public Task WriteAsync(SecurityAuditEvent auditEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(auditEvent);
        cancellationToken.ThrowIfCancellationRequested();

        _db.SecurityAuditEvents.Add(new SecurityAuditRecord
        {
            Id = Guid.NewGuid(),
            EventName = auditEvent.EventName,
            OccurredAt = auditEvent.OccurredAt,
            ChallengeId = auditEvent.ChallengeId,
            UserId = auditEvent.UserId,
            Purpose = auditEvent.Purpose,
            Result = auditEvent.Result,
            CorrelationId = auditEvent.CorrelationId
        });

        return Task.CompletedTask;
    }
}
