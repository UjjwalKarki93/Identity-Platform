using Identity.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Persistence.Repositories;

public sealed class UserLookup : IUserLookup
{
    private readonly Persistence.AppDbContext _db;

    public UserLookup(Persistence.AppDbContext db)
    {
        _db = db;
    }

    public async Task<UserDeliveryTarget?> FindByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken)
            .ConfigureAwait(false);

        return user is null
            ? null
            : new UserDeliveryTarget(user.Id, user.Email, user.CanReceiveOtp);
    }
}
