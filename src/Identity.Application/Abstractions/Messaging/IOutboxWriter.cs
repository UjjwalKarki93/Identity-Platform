namespace Identity.Application.Abstractions.Messaging;

public sealed record OutboxEnvelope(
    Guid Id,
    string MessageType,
    string Payload,
    DateTimeOffset CreatedAt,
    DateTimeOffset AvailableAt);

public interface IOutboxWriter
{
    Task AddAsync(OutboxEnvelope envelope, CancellationToken cancellationToken);
}
