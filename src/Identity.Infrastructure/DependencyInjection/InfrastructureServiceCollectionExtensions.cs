using Identity.Application.Abstractions.Audit;
using Identity.Application.Abstractions.Caching;
using Identity.Application.Abstractions.Email;
using Identity.Application.Abstractions.Messaging;
using Identity.Application.Abstractions.Persistence;
using Identity.Application.Abstractions.Security;
using Identity.Application.Abstractions.Time;
using Identity.Application.Otp;
using Identity.Infrastructure.Caching;
using Identity.Infrastructure.Email;
using Identity.Infrastructure.Messaging;
using Identity.Infrastructure.Messaging.Outbox;
using Identity.Infrastructure.Otp;
using Identity.Infrastructure.Persistence;
using Identity.Infrastructure.Persistence.Audit;
using Identity.Infrastructure.Persistence.Messaging;
using Identity.Infrastructure.Persistence.Repositories;
using Identity.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Identity.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Registers infrastructure adapters used by the API and workers, including PostgreSQL, Redis, and OTP services.
    /// RabbitMQ consumers and the outbox publisher are registered via <see cref="AddIdentityWorkerInfrastructure"/>.
    /// </summary>
    public static IServiceCollection AddIdentityInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var postgres = configuration.GetConnectionString("PostgreSQL")
            ?? "Host=localhost;Port=5432;Database=identity;Username=identity;Password=identity-local-dev-only";

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseNpgsql(postgres, npgsql => npgsql.EnableRetryOnFailure(5));
        });

        var redisConnection = configuration.GetConnectionString("Redis")
            ?? "localhost:6379,abortConnect=false";
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var options = ConfigurationOptions.Parse(redisConnection);
            options.AbortOnConnectFail = false;
            options.ConnectRetry = 3;
            options.ConnectTimeout = 5000;
            return ConnectionMultiplexer.Connect(options);
        });

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IOtpGenerator, CryptographicOtpGenerator>();
        services.AddSingleton<IOtpHasher, OtpHasher>();
        services.AddSingleton<IOtpPayloadProtector, AesGcmOtpPayloadProtector>();
        services.AddSingleton<IOtpRateLimiter, RedisOtpRateLimiter>();

        services.AddScoped<IOtpChallengeRepository, OtpChallengeRepository>();
        services.AddScoped<IUserLookup, UserLookup>();
        services.AddScoped<IOutboxWriter, OutboxWriter>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ISecurityAuditLogger, SecurityAuditLogger>();
        services.AddScoped<IDeliveryIdempotencyStore, DeliveryIdempotencyStore>();

        // Email: Application defines IEmailSender; Infrastructure resolves MailKit SMTP / dev inbox / log-only.
        services.AddSingleton<DevelopmentEmailSender>();
        services.AddSingleton<LogOnlyEmailSender>();
        services.AddSingleton<SmtpEmailSender>();
        services.AddSingleton<IEmailSender, ConfiguredEmailSender>();
        services.AddSingleton<IValidateOptions<EmailOptions>, ProductionEmailOptionsGuard>();

        return services;
    }

    public static IServiceCollection AddIdentityWorkerInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<RabbitMqOptions>()
            .Bind(configuration.GetSection(RabbitMqOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<RabbitMqOptions>, RabbitMqOptionsValidator>();

        services.AddSingleton<IMessagePublisher, RabbitMqMessagePublisher>();
        services.AddScoped<OutboxPublisher>();
        services.AddHostedService<OutboxPublisherHostedService>();
        services.AddHostedService<OtpRetentionCleanupHostedService>();

        return services;
    }
}

public sealed class ProductionEmailOptionsGuard : IValidateOptions<EmailOptions>
{
    private readonly IHostEnvironment _environment;

    public ProductionEmailOptionsGuard(IHostEnvironment environment)
    {
        _environment = environment;
    }

    public ValidateOptionsResult Validate(string? name, EmailOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (_environment.IsProduction() && options.AllowPlaintextDevInbox)
        {
            return ValidateOptionsResult.Fail("Email:AllowPlaintextDevInbox cannot be enabled in Production.");
        }

        return ValidateOptionsResult.Success;
    }
}
