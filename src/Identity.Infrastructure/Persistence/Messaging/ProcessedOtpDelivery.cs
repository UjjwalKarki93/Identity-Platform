namespace Identity.Infrastructure.Persistence.Messaging;

public sealed class ProcessedOtpDelivery
{
    public Guid MessageId { get; set; }

    public DateTimeOffset ProcessedAt { get; set; }
}
