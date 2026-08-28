namespace Identity.Application.Abstractions.Persistence;

public sealed record UserDeliveryTarget(Guid UserId, string Email, bool CanReceiveOtp);

public interface IUserLookup
{
    Task<UserDeliveryTarget?> FindByIdAsync(Guid userId, CancellationToken cancellationToken);
}
