using Identity.Application.DependencyInjection;
using Identity.Infrastructure.DependencyInjection;
using Identity.Infrastructure.Observability;
using Identity.Workers;
using Identity.Workers.Consumers;

ApplicationBootstrap.GuardedRun("Identity.Workers", () =>
{
    var builder = WebApplication.CreateBuilder(args);
    builder.UseIdentitySerilog("Identity.Workers");
    builder.Services.AddIdentityApplication(builder.Configuration);
    builder.Services.AddIdentityInfrastructure(builder.Configuration);
    builder.Services.AddIdentityWorkerInfrastructure(builder.Configuration);
    builder.Services.AddIdentityOpenTelemetry(builder.Configuration, "Identity.Workers");
    builder.Services.AddHostedService<OtpDeliveryConsumer>();
    builder.Services.AddHostedService<WorkerHost>();

    var app = builder.Build();
    app.MapIdentityObservability();

    // Liveness only. Queue consumers and dependency readiness are not registered as health checks.
    app.MapGet("/health", () => Results.Json(new { status = "ok" }));

    app.Run();
});

public partial class Program;
