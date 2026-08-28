# OTP architecture

This document describes the OTP engine only. It does not implement login, passwords, JWT, MFA/TOTP, passkeys, OAuth/OIDC, or authorization.

## Architecture

```text
Client
  |
Identity.Api  (HTTP: request / verify / resend / invalidate)
  |
Application use cases
  |
+------------------+------------------+
|                  |                  |
PostgreSQL      Redis              (no direct RabbitMQ from API)
  |  otp_challenges
  |  outbox_messages     rate limits / resend cooldown
  |
Workers: outbox publisher
  |
RabbitMQ  identity.workers / identity.otp.delivery
  |
Workers: OtpDeliveryConsumer
  |
IEmailSender (MailKit Smtp / Development / LogOnly / AmazonSes / Resend)
```

PostgreSQL is the durable source of truth for challenges, outbox rows, audit events, and delivery idempotency. Redis is ephemeral rate limiting only. RabbitMQ carries delivery commands after the outbox commit.

## Request flow

1. API validates the body and records a correlation id (`TraceIdentifier`).
2. Application applies per-user and per-IP Redis rate limits (fail-closed by default).
3. Application looks up the user. Missing or ineligible users still receive the generic HTTP response; a dummy generate+hash equalizes work. No "user not found" is returned or logged.
4. Pending challenges for the same user and purpose are invalidated.
5. A cryptographically random numeric OTP is generated, hashed (PBKDF2-SHA256 + salt, constant-time verify), and stored. Plaintext is never written to `otp_challenges`.
6. Plaintext is AES-GCM encrypted with `Otp:PayloadProtectionKey` and placed in `outbox_messages.payload` in the **same** database transaction.
7. The API returns a generic message plus a `challengeId` (real when a challenge was persisted, random otherwise).

## Verification flow

1. Per-IP verify rate limit.
2. Load challenge by id. Missing challenges return `{ succeeded: false, reason: "invalid" }` (no not-found distinction).
3. Domain invariants: cannot verify expired, consumed, locked, or invalidated challenges.
4. Hash verify with constant-time compare.
5. Failure increments `failed_attempts` and locks at `MaxVerificationAttempts`.
6. Success marks consumed and sets `consumed_at`. Replay is impossible after consume.
7. Concurrent verifies use PostgreSQL `xmin` as an optimistic concurrency token. `DbUpdateConcurrencyException` maps to a consumed/invalid result so two requests cannot both succeed.

## Resend flow

1. Load previous challenge. Unknown ids still return the generic accepted message.
2. Per-user/IP request limits plus a Redis `SET NX` resend cooldown.
3. Invalidate the previous pending challenge (and siblings).
4. Generate a **new** code, hash, persist, outbox, commit. The previous code is never resent.

## Invalidate flow

Marks a challenge invalidated with `invalidated_at`. Idempotent if already consumed or invalidated. Used by resend and the public invalidate endpoint.

## PostgreSQL role

| Table | Purpose |
|-------|---------|
| `users` | Minimum identity row for delivery targeting (no registration API) |
| `otp_challenges` | Hashed OTP, status, expiry, attempts, `xmin` concurrency |
| `outbox_messages` | Transactional delivery commands (ciphertext payload) |
| `otp_delivery_processed` | Worker idempotency (message id primary key) |
| `security_audit_events` | Durable security events without OTP plaintext |

Indexes: `(user_id, purpose, status, created_at)`, `expires_at`, `created_at` on challenges; `(status, available_at)` on outbox.

## Redis role

Atomic `INCR` + `EXPIRE` (Lua) for windows. `SET NX EX` for resend cooldown. Keys use hashed IP (`SHA-256`), never metric labels.

**Failure policy:** `RateLimiting:FailClosed` defaults to `true`. Redis outages deny request/resend/verify (429) rather than allowing brute force. This can make OTP unavailable during Redis downtime; set `FailClosed` to `false` only with an explicit operational decision.

## RabbitMQ role

Existing exchanges are unchanged. This feature **adds**:

| Name | Kind | Purpose |
|------|------|---------|
| `identity.otp.delivery` | queue | OTP delivery work |
| bind `identity.workers` → queue | `otp.delivery` | Publish path |
| bind `identity.retry.requeue` → queue | `otp.delivery` | After 30s retry wait |

The queue dead-letters to `identity.retry` (existing 30s wait), then `identity.retry.requeue` returns the message to `identity.otp.delivery`. After `Otp:MaxDeliveryAttempts` the consumer publishes to `identity.dlx` / `identity.dead-letter`.

Credentials come from configuration (`RabbitMq:Password` / `RabbitMq__Password`). Nothing is hardcoded for production.

If RabbitMQ was already initialized from an older `definitions.json`, recreate the RabbitMQ volume or declare the new queue via management UI / worker startup declare.

## Outbox role

API never publishes to RabbitMQ. Create challenge + outbox in one `SaveChanges` transaction.

The outbox publisher (worker) uses `SELECT ... FOR UPDATE SKIP LOCKED`, publishes, and marks `published`. Publish failures use exponential backoff with jitter on `available_at` and eventually `Failed`.

### Security tradeoff: plaintext OTP in transit of delivery

Delivery requires the code. The challenge table stores only a hash. The outbox (and therefore RabbitMQ) stores **AES-GCM ciphertext** of the code, not plaintext. The 32-byte key is `Otp:PayloadProtectionKey` (environment / secret store). Logs, traces, and metrics never include plaintext, hash, or ciphertext.

After a process crash, ciphertext may remain in PostgreSQL until retention cleanup. Treat the protection key as a secret equivalent to the ability to send OTPs.

## Worker role

- `OutboxPublisherHostedService` — poll and publish.
- `OtpDeliveryConsumer` — decrypt, send email, ack.
- `OtpRetentionCleanupHostedService` — bounded deletes of challenges older than `RetentionDays` (not immediately on expiry).
- Duplicate RabbitMQ deliveries: insert into `otp_delivery_processed` before send; unique violation skips; send failure **releases** the claim so retry can proceed.

## Email

`IEmailSender` is provider-based (`Email:Provider`). Use cases depend only on the abstraction. Switch vendors by configuration; add an HTTP/SDK sender later without changing handlers.

| Provider | Behavior |
|----------|----------|
| `Development` | Logs metadata. Writes `otp-dev-inbox/` when allowed. If `Email:Smtp:Host` is also set, sends SMTP as well. |
| `LogOnly` | Logs metadata. No network send. |
| `Smtp` | MailKit SMTP (generic). |
| `Brevo` | MailKit SMTP to `smtp-relay.brevo.com`. |
| `AmazonSes` | Same MailKit adapter; set `Email:Smtp` to the SES SMTP endpoint. Native SES HTTP can replace this later. |
| `Resend` | Same MailKit adapter; set `Email:Smtp` to `smtp.resend.com`. Native Resend HTTP can replace this later. |

Rules:

- Always logs metadata only (from, destination **host**, subject). Never logs body/OTP.
- File inbox with plaintext OTP only when **all** of: `Email:Provider=Development`, `Email:AllowPlaintextDevInbox=true`, environment is Development (rejected in Production).
- SMTP password belongs in environment variables (`Email__Smtp__Password`), never in git.
- Development OTP mail is read in Mailpit, not on yopmail.com, unless you point `Email:Smtp` at a public SMTP server. Seeded users still use `@yopmail.com` addresses.

## Retry and DLQ

1. Consumer failure → nack without requeue → `identity.retry` → 30s TTL wait (existing topology) → requeue.
2. After max attempts → publish to `identity.dlx` and ack.
3. Outbox publisher has a separate bounded retry before the message is marked failed.

Busy-loops are not used. Delays are the wait queue and outbox `available_at`.

## Idempotency

RabbitMQ is at-least-once. `otp_delivery_processed.message_id` is the idempotency key (outbox id / RabbitMQ `message-id`). Duplicate delivery does not send a second email after a successful claim.

## Concurrency

Optimistic concurrency via PostgreSQL `xmin` mapped to `OtpChallenge.RowVersion`. Chosen because it requires no extra column, works with EF Core, and serializes conflicting verifications. The second saver receives `DbUpdateConcurrencyException` and cannot consume an already consumed row.

## Secret handling

| Secret | Storage |
|--------|---------|
| PostgreSQL password | Connection string / env |
| RabbitMQ password | `RabbitMq:Password` / env |
| AES-GCM payload key | `Otp:PayloadProtectionKey` (base64 32 bytes) |
| SMTP/API email secrets | `Email:Smtp:Password` / env (`Email__Smtp__Password`) |

Development `appsettings.Development.json` contains **local-only** placeholders matching Compose. Do not use them in shared or production environments.

## Observability

Meter `Identity.Otp`, activity source `Identity.Otp`. Counters: requests, verification success/failure, expired, locked, resend, invalidated, delivery success/failure/retry.

Tags: `purpose`, `reason` only (low cardinality). Never email, phone, OTP, IP, or user id.

Spans: `otp.request`, `otp.verify`, `otp.resend`, `otp.delivery`. Attributes: purpose, challenge id, message id — never the code.

Structured logs: event name, challenge id, user id, purpose, correlation id, result. Exceptions are not logged with request bodies.

## Configuration

See `Otp`, `Email`, `RateLimiting`, `RabbitMq`, and `ConnectionStrings` in `appsettings.json`. Invalid options fail startup (`ValidateOnStart`).
