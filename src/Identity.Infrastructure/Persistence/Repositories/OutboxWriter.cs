using Identity.Application.Abstractions.Messaging;
using Identity.Infrastructure.Persistence.Messaging;

namespace Identity.Infrastructure.Persistence.Repositories;

public sealed class OutboxWriter : IOutboxWriter
{
    private readonly Persistence.AppDbContext _db;

    public OutboxWriter(Persistence.AppDbContext db)
    {
        _db = db;
    }

    public Task AddAsync(OutboxEnvelope envelope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        cancellationToken.ThrowIfCancellationRequested();

        _db.OutboxMessages.Add(new OutboxMessage
        {
            Id = envelope.Id,
            MessageType = envelope.MessageType,
            Payload = envelope.Payload,
            CreatedAt = envelope.CreatedAt,
            AvailableAt = envelope.AvailableAt,
            AttemptCount = 0,
            Status = OutboxStatus.Pending
        });

        return Task.CompletedTask;
    }
}
