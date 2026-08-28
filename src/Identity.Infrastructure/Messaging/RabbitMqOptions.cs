using Microsoft.Extensions.Options;

namespace Identity.Infrastructure.Messaging;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; set; } = "localhost";

    public int Port { get; set; } = 5672;

    public string UserName { get; set; } = "identity";

    public string Password { get; set; } = string.Empty;

    public string VirtualHost { get; set; } = "/";

    public string WorkersExchange { get; set; } = "identity.workers";

    public string RetryExchange { get; set; } = "identity.retry";

    public string DeadLetterExchange { get; set; } = "identity.dlx";

    public string DeliveryQueue { get; set; } = "identity.otp.delivery";

    public string DeliveryRoutingKey { get; set; } = "otp.delivery";

    public ushort PrefetchCount { get; set; } = 16;
}

public sealed class RabbitMqOptionsValidator : IValidateOptions<RabbitMqOptions>
{
    public ValidateOptionsResult Validate(string? name, RabbitMqOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Host))
        {
            errors.Add("RabbitMq:Host is required.");
        }

        if (options.Port is < 1 or > 65535)
        {
            errors.Add("RabbitMq:Port must be a valid TCP port.");
        }

        if (string.IsNullOrWhiteSpace(options.UserName))
        {
            errors.Add("RabbitMq:UserName is required.");
        }

        if (string.IsNullOrWhiteSpace(options.WorkersExchange)
            || string.IsNullOrWhiteSpace(options.RetryExchange)
            || string.IsNullOrWhiteSpace(options.DeadLetterExchange)
            || string.IsNullOrWhiteSpace(options.DeliveryQueue)
            || string.IsNullOrWhiteSpace(options.DeliveryRoutingKey))
        {
            errors.Add("RabbitMq exchange, queue, and routing key names are required.");
        }

        if (options.PrefetchCount is < 1 or > 1000)
        {
            errors.Add("RabbitMq:PrefetchCount must be between 1 and 1000.");
        }

        return errors.Count > 0 ? ValidateOptionsResult.Fail(errors) : ValidateOptionsResult.Success;
    }
}
