# Secrets and configuration

OTP payload protection keys, database passwords, and RabbitMQ passwords are required for the OTP engine. JWT keys and OAuth client secrets are still not used.

## Never commit

- JWT signing keys or encryption keys
- `Otp:PayloadProtectionKey` values intended for shared or production use
- Database passwords
- OAuth client secrets
- RabbitMQ credentials intended for shared or production use
- API keys
- SMTP / email provider API secrets
- Certificates and private keys (`.pem`, `.key`, `.pfx`, `.p12`)
- `.env` files
- Seq or Grafana production admin passwords
- Files under `otp-dev-inbox/` (local plaintext OTP inbox)

`.gitignore` excludes `.env`, key material, local secret files, and `otp-dev-inbox/`. Gitleaks runs on pull requests and `main`.

## Where configuration belongs

| Kind | Location | Examples |
|------|----------|----------|
| Local development | `.env` (untracked), `appsettings.Development.json` | Host ports, local Compose passwords, Seq URL, development AES key |
| GitHub Actions | Repository secrets / built-in `GITHUB_TOKEN` | GHCR publish uses `GITHUB_TOKEN` |
| Deployment | Orchestrator / vault / platform secret store | PostgreSQL password, RabbitMQ password, Grafana admin password, TLS material, `Otp__PayloadProtectionKey` |

`.env.example` contains **names and empty placeholders only**.

## Local Compose defaults

Compose supplies development-only defaults when variables are unset (`identity-local-dev-only`). Those values exist so `docker compose up` works from a clean checkout. They are not production credentials. Override them in `.env` for any shared machine.

Seq starts with `SEQ_FIRSTRUN_NOAUTHENTICATION=true` for local development only.

`appsettings.Development.json` includes a **development-only** 32-byte AES key for OTP outbox protection. Replace it for any non-local environment.

## Application configuration

| Setting | Environment variable | Purpose |
|---------|----------------------|---------|
| `Seq:ServerUrl` | `Seq__ServerUrl` | Serilog ingestion URL |
| `OpenTelemetry:OtlpEndpoint` | `OpenTelemetry__OtlpEndpoint` | Optional OTLP exporter |
| `ConnectionStrings:PostgreSQL` | `ConnectionStrings__PostgreSQL` | Npgsql connection string |
| `ConnectionStrings:Redis` | `ConnectionStrings__Redis` | Redis endpoint |
| `RabbitMq:Password` | `RabbitMq__Password` | AMQP password |
| `Otp:PayloadProtectionKey` | `Otp__PayloadProtectionKey` | Base64 32-byte AES-GCM key for OTP delivery payloads |
| `Email:Provider` | `Email__Provider` | `Development`, `LogOnly`, `Smtp`, `Brevo`, `AmazonSes`, or `Resend` |
| `Email:Smtp:Host` | `Email__Smtp__Host` | SMTP hostname. Development default is Mailpit `localhost` |
| `Email:Smtp:Password` | `Email__Smtp__Password` | SMTP password or API key used as SMTP password |

Do not put production connection strings or production payload keys in `appsettings.json`.
