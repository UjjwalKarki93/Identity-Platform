using Identity.Application.Otp;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Identity.Infrastructure.Observability;

public static class OpenTelemetryServiceCollectionExtensions
{
    public static IServiceCollection AddIdentityOpenTelemetry(
        this IServiceCollection services,
        IConfiguration configuration,
        string serviceName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);

        var otlpEndpoint = configuration["OpenTelemetry:OtlpEndpoint"];

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName: serviceName, serviceNamespace: "identity"))
            .WithTracing(tracing =>
            {
                tracing.AddAspNetCoreInstrumentation();
                tracing.AddHttpClientInstrumentation();
                tracing.AddSource(OtpInstrumentation.ActivitySourceName);
                AddOtlpExporterIfConfigured(tracing, otlpEndpoint);
            })
            .WithMetrics(metrics =>
            {
                metrics.AddAspNetCoreInstrumentation();
                metrics.AddHttpClientInstrumentation();
                metrics.AddMeter(OtpMetrics.MeterName);
                metrics.AddPrometheusExporter();
                AddOtlpExporterIfConfigured(metrics, otlpEndpoint);
            });

        return services;
    }

    public static WebApplication MapIdentityObservability(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // Runtime instrumentation only. Business metrics are not defined in this phase.
        app.MapPrometheusScrapingEndpoint("/metrics");
        return app;
    }

    private static void AddOtlpExporterIfConfigured(TracerProviderBuilder tracing, string? otlpEndpoint)
    {
        if (Uri.TryCreate(otlpEndpoint, UriKind.Absolute, out var endpoint))
        {
            tracing.AddOtlpExporter(options => options.Endpoint = endpoint);
        }
    }

    private static void AddOtlpExporterIfConfigured(MeterProviderBuilder metrics, string? otlpEndpoint)
    {
        if (Uri.TryCreate(otlpEndpoint, UriKind.Absolute, out var endpoint))
        {
            metrics.AddOtlpExporter(options => options.Endpoint = endpoint);
        }
    }
}
