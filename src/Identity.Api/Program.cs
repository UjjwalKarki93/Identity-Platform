using System.Text.Json.Serialization;
using Identity.Api;
using Identity.Api.Development;
using Identity.Api.Endpoints.Otp;
using Identity.Application.DependencyInjection;
using Identity.Infrastructure.DependencyInjection;
using Identity.Infrastructure.Observability;
using Microsoft.OpenApi;

ApplicationBootstrap.GuardedRun("Identity.Api", () =>
{
    var builder = WebApplication.CreateBuilder(args);
    builder.UseIdentitySerilog("Identity.Api");
    builder.Services.AddIdentityApplication(builder.Configuration);
    builder.Services.AddIdentityInfrastructure(builder.Configuration);
    builder.Services.AddIdentityOpenTelemetry(builder.Configuration, "Identity.Api");
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<OtpExceptionHandler>();
    builder.Services.ConfigureHttpJsonOptions(options =>
    {
        options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "Identity API",
            Version = "v1",
            Description = "OTP engine only. Development users: Swagger 3fa85f64-5717-4562-b3fc-2c963f66afa6, ujjwalkarki 22222222-2222-2222-2222-222222222222 (er.ujjwal2000@gmail.com). OTP email sent by worker via MailKit/Brevo SMTP."
        });
        options.SupportNonNullableReferenceTypes();
    });

    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddScoped<DevelopmentUserSeedService>();
        builder.Services.AddHostedService<DevelopmentIdentitySeeder>();
    }

    var app = builder.Build();
    app.UseExceptionHandler();
    app.UseIdentityRequestLogging();

    if (!app.Environment.IsProduction())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "Identity API v1");
            options.RoutePrefix = "swagger";
            options.DisplayRequestDuration();
        });
    }

    app.MapIdentityObservability();
    app.MapOtpEndpoints();

    // Liveness only. Do not treat this as readiness of PostgreSQL, Redis, or RabbitMQ.
    app.MapGet("/health", () => Results.Json(new { status = "ok" }))
        .WithTags("Health")
        .WithName("Health")
        .Produces<object>(StatusCodes.Status200OK);

    app.Run();
});

public partial class Program;
