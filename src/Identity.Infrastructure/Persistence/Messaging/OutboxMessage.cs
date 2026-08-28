namespace Identity.Infrastructure.Persistence.Messaging;

public enum OutboxStatus
{
    Pending = 1,
    Published = 2,
    Failed = 3
}

public sealed class OutboxMessage
{
    public Guid Id { get; set; }

    public string MessageType { get; set; } = null!;

    public string Payload { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset AvailableAt { get; set; }

    public DateTimeOffset? PublishedAt { get; set; }

    public DateTimeOffset? ProcessedAt { get; set; }

    public int AttemptCount { get; set; }

    public string? LastError { get; set; }

    public OutboxStatus Status { get; set; }
}
