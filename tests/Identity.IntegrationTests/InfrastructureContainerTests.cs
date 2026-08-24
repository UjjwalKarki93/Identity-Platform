using Npgsql;
using RabbitMQ.Client;
using StackExchange.Redis;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Testcontainers.Redis;

namespace Identity.IntegrationTests;

public sealed class InfrastructureContainerTests
{
    [Fact(Timeout = 180_000)]
    public async Task PostgreSql_Starts_And_Accepts_Queries()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:18.6-alpine").Build();

        await postgres.StartAsync();

        await using var connection = new NpgsqlConnection(postgres.GetConnectionString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1";
        var result = await command.ExecuteScalarAsync();

        Assert.Equal(1, Convert.ToInt32(result));
    }

    [Fact(Timeout = 180_000)]
    public async Task Redis_Starts_And_Accepts_Ping()
    {
        await using var redis = new RedisBuilder("redis:7.4.10-alpine").Build();

        await redis.StartAsync();

        await using var multiplexer = await ConnectionMultiplexer.ConnectAsync(redis.GetConnectionString());
        var latency = await multiplexer.GetDatabase().PingAsync();

        Assert.True(latency >= TimeSpan.Zero);
    }

    [Fact(Timeout = 180_000)]
    public async Task RabbitMq_Starts_And_Accepts_Connections()
    {
        await using var rabbitMq = new RabbitMqBuilder("rabbitmq:4.2.9-management-alpine").Build();

        await rabbitMq.StartAsync();

        var factory = new ConnectionFactory
        {
            Uri = new Uri(rabbitMq.GetConnectionString())
        };

        await using var connection = await factory.CreateConnectionAsync();
        Assert.True(connection.IsOpen);
    }
}
