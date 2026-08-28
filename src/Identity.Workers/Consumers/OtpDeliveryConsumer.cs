using System.Text;
using Identity.Application.Otp;
using Identity.Application.Otp.Delivery;
using Identity.Infrastructure.Messaging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Identity.Workers.Consumers;

public sealed class OtpDeliveryConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqOptions _options;
    private readonly OtpOptions _otp;
    private readonly ILogger<OtpDeliveryConsumer> _logger;

    public OtpDeliveryConsumer(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqOptions> options,
        IOptions<OtpOptions> otpOptions,
        ILogger<OtpDeliveryConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _otp = otpOptions.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.Host,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost,
            AutomaticRecoveryEnabled = true,
            TopologyRecoveryEnabled = true
        };

        await using var connection = await factory.CreateConnectionAsync("identity-otp-consumer", stoppingToken)
            .ConfigureAwait(false);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken)
            .ConfigureAwait(false);

        await channel.BasicQosAsync(0, _options.PrefetchCount, false, stoppingToken).ConfigureAwait(false);
        await DeclareTopologyAsync(channel, stoppingToken).ConfigureAwait(false);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var messageId = ea.BasicProperties.MessageId ?? Guid.NewGuid().ToString("D");
            try
            {
                var payload = Encoding.UTF8.GetString(ea.Body.Span);
                await using var scope = _scopeFactory.CreateAsyncScope();
                var processor = scope.ServiceProvider.GetRequiredService<IOtpDeliveryProcessor>();
                await processor.ProcessAsync(messageId, payload, stoppingToken).ConfigureAwait(false);
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                var attempts = GetDeathCount(ea.BasicProperties) + 1;
                _logger.LogWarning(
                    ex,
                    "OTP delivery consumer failed. Event={Event} MessageId={MessageId} Attempt={Attempt}",
                    "OtpDeliveryConsumerFailed",
                    messageId,
                    attempts);

                if (attempts >= _otp.MaxDeliveryAttempts)
                {
                    var deadProperties = new BasicProperties
                    {
                        Persistent = true,
                        MessageId = messageId,
                        ContentType = "application/json",
                        DeliveryMode = DeliveryModes.Persistent
                    };
                    await channel.BasicPublishAsync(
                            exchange: _options.DeadLetterExchange,
                            routingKey: string.Empty,
                            mandatory: false,
                            basicProperties: deadProperties,
                            body: ea.Body,
                            cancellationToken: stoppingToken)
                        .ConfigureAwait(false);
                    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken)
                        .ConfigureAwait(false);
                    return;
                }

                scopeFactoryMetricsRetry();
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken)
                    .ConfigureAwait(false);
            }
        };

        await channel.BasicConsumeAsync(
                queue: _options.DeliveryQueue,
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken)
            .ConfigureAwait(false);

        _logger.LogInformation("OTP delivery consumer started. Queue={Queue}", _options.DeliveryQueue);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // graceful shutdown
        }
    }

    private void scopeFactoryMetricsRetry()
    {
        using var scope = _scopeFactory.CreateScope();
        scope.ServiceProvider.GetRequiredService<OtpMetrics>().DeliveryRetried();
    }

    private async Task DeclareTopologyAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await channel.QueueDeclareAsync(
                queue: _options.DeliveryQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-dead-letter-exchange"] = _options.RetryExchange,
                    ["x-dead-letter-routing-key"] = _options.DeliveryRoutingKey
                },
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        await channel.QueueBindAsync(
                queue: _options.DeliveryQueue,
                exchange: _options.WorkersExchange,
                routingKey: _options.DeliveryRoutingKey,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        await channel.QueueBindAsync(
                queue: _options.DeliveryQueue,
                exchange: "identity.retry.requeue",
                routingKey: _options.DeliveryRoutingKey,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    private static int GetDeathCount(IReadOnlyBasicProperties properties)
    {
        if (properties.Headers is null
            || !properties.Headers.TryGetValue("x-death", out var raw)
            || raw is not System.Collections.IList list)
        {
            return 0;
        }

        var total = 0;
        foreach (var entry in list)
        {
            if (entry is IDictionary<string, object> table
                && table.TryGetValue("count", out var count))
            {
                total += Convert.ToInt32(count);
            }
        }

        return total;
    }
}
