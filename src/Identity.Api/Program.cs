using Identity.Infrastructure.DependencyInjection;
using Identity.Infrastructure.Observability;

ApplicationBootstrap.GuardedRun("Identity.Api", () =>
{
    var builder = WebApplication.CreateBuilder(args);
    builder.UseIdentitySerilog("Identity.Api");
    builder.Services.AddIdentityInfrastructure(builder.Configuration);
    builder.Services.AddIdentityOpenTelemetry(builder.Configuration, "Identity.Api");

    var app = builder.Build();
    app.UseIdentityRequestLogging();
    app.MapIdentityObservability();

    // Liveness only. Do not treat this as readiness of PostgreSQL, Redis, or RabbitMQ.
    app.MapGet("/health", () => Results.Json(new { status = "ok" }));

    app.Run();
});

public partial class Program;
