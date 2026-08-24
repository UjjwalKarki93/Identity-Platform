using Serilog;

namespace Identity.Infrastructure.Observability;

public static class ApplicationBootstrap
{
    public static void GuardedRun(string applicationName, Action run)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationName);
        ArgumentNullException.ThrowIfNull(run);

        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .CreateBootstrapLogger();

        try
        {
            run();
        }
        catch (Exception exception)
        {
            Log.Fatal(exception, "{Application} terminated unexpectedly", applicationName);
            throw;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
