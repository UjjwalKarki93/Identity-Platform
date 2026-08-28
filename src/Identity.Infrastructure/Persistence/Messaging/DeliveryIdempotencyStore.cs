using Identity.Application.Abstractions.Messaging;
using Identity.Application.Abstractions.Time;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Persistence.Messaging;

public sealed class DeliveryIdempotencyStore : IDeliveryIdempotencyStore
{
    private readonly Persistence.AppDbContext _db;
    private readonly IClock _clock;

    public DeliveryIdempotencyStore(Persistence.AppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<bool> TryClaimAsync(Guid messageId, CancellationToken cancellationToken)
    {
        try
        {
            _db.ProcessedOtpDeliveries.Add(new ProcessedOtpDelivery
            {
                MessageId = messageId,
                ProcessedAt = _clock.UtcNow
            });
            await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateException)
        {
            _db.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task ReleaseAsync(Guid messageId, CancellationToken cancellationToken)
    {
        var row = await _db.ProcessedOtpDeliveries
            .SingleOrDefaultAsync(x => x.MessageId == messageId, cancellationToken)
            .ConfigureAwait(false);
        if (row is null)
        {
            return;
        }

        _db.ProcessedOtpDeliveries.Remove(row);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
