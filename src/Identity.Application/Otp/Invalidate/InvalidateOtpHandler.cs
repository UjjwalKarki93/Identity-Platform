using Identity.Application.Abstractions.Audit;
using Identity.Application.Abstractions.Persistence;
using Identity.Application.Abstractions.Time;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Otp.Invalidate;

public sealed class InvalidateOtpHandler
{
    private readonly IOtpChallengeRepository _challenges;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISecurityAuditLogger _audit;
    private readonly IClock _clock;
    private readonly OtpMetrics _metrics;
    private readonly ILogger<InvalidateOtpHandler> _logger;

    public InvalidateOtpHandler(
        IOtpChallengeRepository challenges,
        IUnitOfWork unitOfWork,
        ISecurityAuditLogger audit,
        IClock clock,
        OtpMetrics metrics,
        ILogger<InvalidateOtpHandler> logger)
    {
        _challenges = challenges;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _clock = clock;
        _metrics = metrics;
        _logger = logger;
    }

    public async Task<InvalidateOtpResult> Handle(InvalidateOtpCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var challenge = await _challenges.GetByIdAsync(command.ChallengeId, cancellationToken)
            .ConfigureAwait(false);
        if (challenge is null)
        {
            return new InvalidateOtpResult(true, "processed");
        }

        var now = _clock.UtcNow;
        challenge.Invalidate(now);
        _metrics.Invalidated(challenge.Purpose.ToString());

        await _audit.WriteAsync(
                new SecurityAuditEvent(
                    OtpAuditEvents.Invalidated,
                    now,
                    challenge.Id,
                    challenge.UserId,
                    challenge.Purpose,
                    Result: "invalidated",
                    command.CorrelationId),
                cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Verify.OtpConcurrencyException)
        {
            return new InvalidateOtpResult(true, "processed");
        }

        _logger.LogInformation(
            "OTP invalidated. Event={Event} ChallengeId={ChallengeId} UserId={UserId} Purpose={Purpose} CorrelationId={CorrelationId}",
            OtpAuditEvents.Invalidated,
            challenge.Id,
            challenge.UserId,
            challenge.Purpose,
            command.CorrelationId);

        return new InvalidateOtpResult(true, "processed");
    }
}
