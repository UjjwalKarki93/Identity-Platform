using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Identity.Application.Otp;

public static class OtpInstrumentation
{
    public const string MeterName = "Identity.Otp";
    public const string ActivitySourceName = "Identity.Otp";

    public static readonly ActivitySource ActivitySource = new(ActivitySourceName);
}

public sealed class OtpMetrics
{
    public const string MeterName = OtpInstrumentation.MeterName;

    private readonly Counter<long> _requests;
    private readonly Counter<long> _verificationSuccess;
    private readonly Counter<long> _verificationFailure;
    private readonly Counter<long> _expired;
    private readonly Counter<long> _locked;
    private readonly Counter<long> _resend;
    private readonly Counter<long> _invalidated;
    private readonly Counter<long> _deliverySuccess;
    private readonly Counter<long> _deliveryFailure;
    private readonly Counter<long> _deliveryRetry;

    public OtpMetrics()
    {
        var meter = new Meter(MeterName);
        _requests = meter.CreateCounter<long>("otp_requests_total", description: "OTP request attempts.");
        _verificationSuccess = meter.CreateCounter<long>("otp_verification_success_total", description: "Successful OTP verifications.");
        _verificationFailure = meter.CreateCounter<long>("otp_verification_failure_total", description: "Failed OTP verifications.");
        _expired = meter.CreateCounter<long>("otp_expired_total", description: "OTP challenges that were expired at verification.");
        _locked = meter.CreateCounter<long>("otp_locked_total", description: "OTP challenges locked after failed attempts.");
        _resend = meter.CreateCounter<long>("otp_resend_total", description: "OTP resend attempts.");
        _invalidated = meter.CreateCounter<long>("otp_invalidated_total", description: "OTP challenges invalidated.");
        _deliverySuccess = meter.CreateCounter<long>("otp_delivery_success_total", description: "Successful OTP email deliveries.");
        _deliveryFailure = meter.CreateCounter<long>("otp_delivery_failure_total", description: "Failed OTP email deliveries.");
        _deliveryRetry = meter.CreateCounter<long>("otp_delivery_retry_total", description: "OTP delivery retries.");
    }

    public void Request(string purpose) =>
        _requests.Add(1, new KeyValuePair<string, object?>("purpose", purpose));

    public void VerificationSucceeded(string purpose) =>
        _verificationSuccess.Add(1, new KeyValuePair<string, object?>("purpose", purpose));

    public void VerificationFailed(string purpose, string reason) =>
        _verificationFailure.Add(1, new("purpose", purpose), new("reason", reason));

    public void Expired(string purpose) =>
        _expired.Add(1, new KeyValuePair<string, object?>("purpose", purpose));

    public void Locked(string purpose) =>
        _locked.Add(1, new KeyValuePair<string, object?>("purpose", purpose));

    public void Resent(string purpose) =>
        _resend.Add(1, new KeyValuePair<string, object?>("purpose", purpose));

    public void Invalidated(string purpose) =>
        _invalidated.Add(1, new KeyValuePair<string, object?>("purpose", purpose));

    public void DeliverySucceeded() => _deliverySuccess.Add(1);

    public void DeliveryFailed() => _deliveryFailure.Add(1);

    public void DeliveryRetried() => _deliveryRetry.Add(1);
}
