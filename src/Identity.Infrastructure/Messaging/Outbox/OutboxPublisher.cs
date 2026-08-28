using Identity.Application.Abstractions.Messaging;
using Identity.Application.Abstractions.Time;
using Identity.Application.Otp;
using Identity.Infrastructure.Persistence;
using Identity.Infrastructure.Persistence.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Identity.Infrastructure.Messaging.Outbox;

public sealed class OutboxPublisher
{
    private const int BatchSize = 50;

    private readonly AppDbContext _db;
    private readonly IMessagePublisher _publisher;
    private readonly IClock _clock;
    private readonly OtpOptions _otp;
    private readonly ILogger<OutboxPublisher> _logger;

    public OutboxPublisher(
        AppDbContext db,
        IMessagePublisher publisher,
        IClock clock,
        IOptions<OtpOptions> otpOptions,
        ILogger<OutboxPublisher> logger)
    {
        _db = db;
        _publisher = publisher;
        _clock = clock;
        _otp = otpOptions.Value;
        _logger = logger;
    }

    public async Task<int> PublishPendingAsync(CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var strategy = _db.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken)
                .ConfigureAwait(false);

            var pending = (int)OutboxStatus.Pending;
            var messages = await _db.OutboxMessages
                .FromSqlInterpolated($"""
                    SELECT id, message_type, payload, created_at, available_at, published_at, processed_at, attempt_count, last_error, status
                    FROM outbox_messages
                    WHERE status = {pending} AND available_at <= {now}
                    ORDER BY created_at
                    LIMIT {BatchSize}
                    FOR UPDATE SKIP LOCKED
                    """)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var published = 0;
            foreach (var message in messages)
            {
                try
                {
                    await _publisher.PublishAsync(
                            OtpRoutingKeys.Delivery,
                            message.Id.ToString("D"),
                            message.Payload,
                            cancellationToken)
                        .ConfigureAwait(false);

                    message.Status = OutboxStatus.Published;
                    message.PublishedAt = _clock.UtcNow;
                    message.LastError = null;
                    published++;
                }
                catch (Exception ex)
                {
                    message.AttemptCount++;
                    message.LastError = Sanitize(ex);
                    message.AvailableAt = _clock.UtcNow.Add(Backoff(message.AttemptCount));

                    if (message.AttemptCount >= _otp.MaxDeliveryAttempts)
                    {
                        message.Status = OutboxStatus.Failed;
                    }

                    _logger.LogWarning(
                        "Outbox publish failed. Event={Event} MessageId={MessageId} AttemptCount={AttemptCount}",
                        "OutboxPublishFailed",
                        message.Id,
                        message.AttemptCount);
                }
            }

            await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return published;
        }).ConfigureAwait(false);
    }

    private static TimeSpan Backoff(int attempt)
    {
        var seconds = Math.Min(120, (int)Math.Pow(2, Math.Min(attempt, 6)));
        var jitterMs = System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 750);
        return TimeSpan.FromSeconds(seconds) + TimeSpan.FromMilliseconds(jitterMs);
    }

    private static string Sanitize(Exception exception)
    {
        var text = $"{exception.GetType().Name}: {exception.Message}";
        return text.Length <= 1024 ? text : text[..1024];
    }
}
