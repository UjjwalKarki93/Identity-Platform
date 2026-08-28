using Identity.Application.Otp;
using Microsoft.AspNetCore.Diagnostics;

namespace Identity.Api.Endpoints.Otp;

public sealed class OtpExceptionHandler : IExceptionHandler
{
    private readonly ILogger<OtpExceptionHandler> _logger;

    public OtpExceptionHandler(ILogger<OtpExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException)
        {
            return false;
        }

        if (exception is not OtpApplicationException otpException)
        {
            _logger.LogError(exception, "Unhandled exception. CorrelationId={CorrelationId}", httpContext.TraceIdentifier);
            httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await httpContext.Response.WriteAsJsonAsync(
                    new HttpValidationProblemDetails
                    {
                        Title = "Internal Server Error",
                        Detail = "An error occurred.",
                        Status = StatusCodes.Status500InternalServerError,
                        Type = "about:blank"
                    },
                    cancellationToken)
                .ConfigureAwait(false);
            return true;
        }

        var status = otpException.Code is OtpErrorCodes.RateLimited or OtpErrorCodes.ResendTooSoon
            ? StatusCodes.Status429TooManyRequests
            : StatusCodes.Status400BadRequest;

        if (otpException.RetryAfter is { } retryAfter)
        {
            httpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
        }

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(
                new HttpValidationProblemDetails
                {
                    Title = status == StatusCodes.Status429TooManyRequests ? "Too Many Requests" : "Bad Request",
                    Detail = otpException.Message,
                    Status = status,
                    Type = otpException.Code
                },
                cancellationToken)
            .ConfigureAwait(false);

        return true;
    }
}
