using Identity.Infrastructure.DependencyInjection;
using Identity.Infrastructure.Observability;
using Identity.Workers;

ApplicationBootstrap.GuardedRun("Identity.Workers", () =>
{
    var builder = WebApplication.CreateBuilder(args);
    builder.UseIdentitySerilog("Identity.Workers");
    builder.Services.AddIdentityInfrastructure(builder.Configuration);
    builder.Services.AddIdentityOpenTelemetry(builder.Configuration, "Identity.Workers");
    builder.Services.AddHostedService<WorkerHost>();

    var app = builder.Build();
    app.MapIdentityObservability();

    // Liveness only. Queue consumers and dependency readiness are not registered yet.
    app.MapGet("/health", () => Results.Json(new { status = "ok" }));

    app.Run();
});

public partial class Program;
