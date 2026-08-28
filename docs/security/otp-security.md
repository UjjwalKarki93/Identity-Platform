# OTP security

Threat model and controls for the OTP engine. Other authentication features are out of scope.

## Threat model

| Threat | Control |
|--------|---------|
| Brute force of a 6-digit code | Short TTL, max verification attempts, lock status, per-IP verify rate limit, per-user/IP request limits |
| Online stuffing across users | Per-IP request and verify windows |
| Replay of a successful code | Consume + `consumed_at`; concurrency token prevents double consume |
| Account enumeration | Generic request/resend responses; no "user not found"; dummy hash work; verify maps missing challenges to `invalid` |
| OTP leakage via DB | Only PBKDF2-SHA256 verifier stored; unique salt; plaintext never in `otp_challenges` |
| OTP leakage via outbox/queue | AES-GCM ciphertext; key not in Git for production; logs omit payload |
| OTP leakage via logs/traces/metrics | Allowlists of fields; no body logging; no OTP labels |
| Resend abuse | Cooldown `SET NX`; new code each resend; previous challenge invalidated |
| Delivery retry storms | Bounded attempts, 30s wait queue, DLQ |
| Duplicate worker processing | Idempotency table with release on failure |
| Redis outage bypassing limits | Fail-closed default |
| Timing attacks on verify | Constant-time hash compare; generic failure reasons |
| Malicious configuration | Options validation at startup; plaintext inbox forbidden in Production |

## Brute force

Default policy: 6 digits, 5 minutes, 5 attempts, then lock. Combined search space is small; **rate limits and lockout** are the real controls, not KDF cost. PBKDF2 iterations are moderate (50,000) so verification cannot be used as an easy CPU DoS while still using a vetted KDF with salt.

## Replay

A consumed challenge cannot be consumed again. Optimistic concurrency (`xmin`) ensures two in-flight verifies cannot both persist success.

## Enumeration

`POST /api/otp/request` always returns: "If the request can be processed, an OTP will be sent." Logs use `OtpRequested` / `accepted`, never "user not found for email X".

## OTP leakage

Do not log OTP, hash, protection key, SMTP passwords, or request bodies that contain `code`. Development file inbox is explicit (`AllowPlaintextDevInbox`) and Development-only. SMTP credentials belong in User Secrets or environment variables, not git.

## Rate limiting

| Limit | Default |
|-------|---------|
| Per user requests | 5 / 15 minutes |
| Per IP requests | 10 / 15 minutes |
| Per IP verifies | 30 / 15 minutes |
| Resend cooldown | 60 seconds |

Redis keys hash the IP. Fail-closed is the default for these controls.

## Storage

- Challenge: hash only.
- Outbox: AES-GCM of the code for delivery (documented tradeoff).
- Audit: event name, ids, purpose, result — no secrets.

## Logging

Serilog structured properties listed in [otp.md](../architecture/otp.md). Seq receives the same sinks as the rest of the platform.

## Delivery security

Email is sent only from workers after a committed outbox row. The API cannot "succeed" HTTP and fail to enqueue atomically: outbox and challenge share one transaction. Ciphertext in RabbitMQ is acceptable only because the key is separate. Rotate `Otp:PayloadProtectionKey` as a secret; in-flight ciphertext becomes undecryptable (messages go to retry/DLQ).
