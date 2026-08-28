namespace Identity.Application.Abstractions.Messaging;

public interface IDeliveryIdempotencyStore
{
    Task<bool> TryClaimAsync(Guid messageId, CancellationToken cancellationToken);

    Task ReleaseAsync(Guid messageId, CancellationToken cancellationToken);
}
