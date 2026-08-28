using Identity.Application.Otp;
using Identity.Application.Otp.Invalidate;
using Identity.Application.Otp.Request;
using Identity.Application.Otp.Resend;
using Identity.Application.Otp.Verify;
using Identity.Contracts.Otp;
using DomainOtpPurpose = Identity.Domain.Otp.OtpPurpose;

namespace Identity.Api.Endpoints.Otp;

public static class OtpEndpoints
{
    public static IEndpointRouteBuilder MapOtpEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var group = app.MapGroup("/api/otp").WithTags("OTP");
        group.MapPost("/request", RequestAsync)
            .WithName("RequestOtp")
            .Accepts<RequestOtpRequest>("application/json")
            .Produces<RequestOtpResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        group.MapPost("/verify", VerifyAsync)
            .WithName("VerifyOtp")
            .Accepts<VerifyOtpRequest>("application/json")
            .Produces<VerifyOtpResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        group.MapPost("/resend", ResendAsync)
            .WithName("ResendOtp")
            .Accepts<ResendOtpRequest>("application/json")
            .Produces<ResendOtpResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        group.MapPost("/invalidate", InvalidateAsync)
            .WithName("InvalidateOtp")
            .Accepts<InvalidateOtpRequest>("application/json")
            .Produces<InvalidateOtpResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);
        return app;
    }

    private static async Task<IResult> RequestAsync(
        RequestOtpRequest request,
        HttpContext httpContext,
        RequestOtpHandler handler,
        CancellationToken cancellationToken)
    {
        if (request is null || request.UserId == Guid.Empty)
        {
            return ValidationProblem("UserId is required.");
        }

        if (!Enum.IsDefined(request.Purpose))
        {
            return ValidationProblem("Purpose is invalid.");
        }

        var result = await handler.Handle(
                new RequestOtpCommand(
                    request.UserId,
                    ToDomain(request.Purpose),
                    GetClientIp(httpContext),
                    httpContext.TraceIdentifier),
                cancellationToken)
            .ConfigureAwait(false);

        return Results.Ok(new RequestOtpResponse(result.ChallengeId, result.Message));
    }

    private static async Task<IResult> VerifyAsync(
        VerifyOtpRequest request,
        HttpContext httpContext,
        VerifyOtpHandler handler,
        CancellationToken cancellationToken)
    {
        if (request is null || request.ChallengeId == Guid.Empty)
        {
            return ValidationProblem("ChallengeId is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Code) || !IsNumericCode(request.Code))
        {
            return Results.Ok(new VerifyOtpResponse(false, OtpFailureReasons.Invalid));
        }

        var result = await handler.Handle(
                new VerifyOtpCommand(
                    request.ChallengeId,
                    request.Code.Trim(),
                    GetClientIp(httpContext),
                    httpContext.TraceIdentifier),
                cancellationToken)
            .ConfigureAwait(false);

        return Results.Ok(new VerifyOtpResponse(result.Succeeded, result.Reason));
    }

    private static async Task<IResult> ResendAsync(
        ResendOtpRequest request,
        HttpContext httpContext,
        ResendOtpHandler handler,
        CancellationToken cancellationToken)
    {
        if (request is null || request.ChallengeId == Guid.Empty)
        {
            return ValidationProblem("ChallengeId is required.");
        }

        var result = await handler.Handle(
                new ResendOtpCommand(
                    request.ChallengeId,
                    GetClientIp(httpContext),
                    httpContext.TraceIdentifier),
                cancellationToken)
            .ConfigureAwait(false);

        return Results.Ok(new ResendOtpResponse(result.ChallengeId, result.Message));
    }

    private static async Task<IResult> InvalidateAsync(
        InvalidateOtpRequest request,
        HttpContext httpContext,
        InvalidateOtpHandler handler,
        CancellationToken cancellationToken)
    {
        if (request is null || request.ChallengeId == Guid.Empty)
        {
            return ValidationProblem("ChallengeId is required.");
        }

        var result = await handler.Handle(
                new InvalidateOtpCommand(request.ChallengeId, httpContext.TraceIdentifier),
                cancellationToken)
            .ConfigureAwait(false);

        return Results.Ok(new InvalidateOtpResponse(result.Succeeded, result.Reason));
    }

    private static DomainOtpPurpose ToDomain(Identity.Contracts.Otp.OtpPurpose purpose) =>
        purpose switch
        {
            Identity.Contracts.Otp.OtpPurpose.EmailVerification => DomainOtpPurpose.EmailVerification,
            Identity.Contracts.Otp.OtpPurpose.PasswordReset => DomainOtpPurpose.PasswordReset,
            Identity.Contracts.Otp.OtpPurpose.Login => DomainOtpPurpose.Login,
            Identity.Contracts.Otp.OtpPurpose.Mfa => DomainOtpPurpose.Mfa,
            _ => throw new OtpApplicationException(OtpErrorCodes.Validation, "Purpose is invalid.")
        };

    private static bool IsNumericCode(string code)
    {
        if (code.Length < OtpOptions.MinLength || code.Length > OtpOptions.MaxLength)
        {
            return false;
        }

        foreach (var ch in code)
        {
            if (ch is < '0' or > '9')
            {
                return false;
            }
        }

        return true;
    }

    private static string GetClientIp(HttpContext httpContext)
    {
        var forwarded = httpContext.Request.Headers["X-Forwarded-For"].ToString();
        if (!string.IsNullOrWhiteSpace(forwarded))
        {
            var first = forwarded.Split(',')[0].Trim();
            if (first.Length > 0)
            {
                return first;
            }
        }

        return httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    private static IResult ValidationProblem(string detail) =>
        Results.Problem(
            title: "Invalid request",
            detail: detail,
            statusCode: StatusCodes.Status400BadRequest,
            type: OtpErrorCodes.Validation);
}
