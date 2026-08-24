# Secrets and configuration

Authentication secrets (JWT keys, OAuth client secrets, OTP seeds, and similar) are not used in this phase. The rules below still apply so they are not introduced unsafely later.

## Never commit

- JWT signing keys or encryption keys
- Database passwords
- OAuth client secrets
- RabbitMQ credentials intended for shared or production use
- API keys
- Certificates and private keys (`.pem`, `.key`, `.pfx`, `.p12`)
- `.env` files
- Seq or Grafana production admin passwords

`.gitignore` excludes `.env`, key material, and local secret files. Gitleaks runs on pull requests and `main`.

## Where configuration belongs

| Kind | Location | Examples |
|------|----------|----------|
| Local development | `.env` (untracked), `appsettings.Development.json` | Host ports, local Compose passwords, Seq URL `http://localhost:5341` |
| GitHub Actions | Repository secrets / built-in `GITHUB_TOKEN` | GHCR publish uses `GITHUB_TOKEN`. No identity secrets are required yet |
| Deployment | Orchestrator / vault / platform secret store | PostgreSQL password, RabbitMQ password, Grafana admin password, TLS material, future JWT and OAuth secrets |

`.env.example` contains **names and empty placeholders only**.

## Local Compose defaults

Compose supplies development-only defaults when variables are unset (`identity-local-dev-only`). Those values exist so `docker compose up` works from a clean checkout. They are not production credentials. Override them in `.env` for any shared machine.

Seq starts with `SEQ_FIRSTRUN_NOAUTHENTICATION=true` for local development only.

## Application configuration

| Setting | Environment variable | Purpose |
|---------|----------------------|---------|
| `Seq:ServerUrl` | `Seq__ServerUrl` | Serilog ingestion URL |
| `OpenTelemetry:OtlpEndpoint` | `OpenTelemetry__OtlpEndpoint` | Optional OTLP exporter |

Do not put production connection strings in `appsettings.json`.
