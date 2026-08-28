namespace Identity.Application.Abstractions.Messaging;

public interface IMessagePublisher
{
    Task PublishAsync(
        string routingKey,
        string messageId,
        string payload,
        CancellationToken cancellationToken);
}
