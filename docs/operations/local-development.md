# Local development

## What this phase provides

Local Docker Compose infrastructure for data stores and observability, plus compile-ready API, worker, and frontend images. Identity product features are not implemented.

## Prerequisites

- Docker Desktop with Linux containers
- .NET SDK matching `global.json` (10.0.x, latest feature band)
- Node.js 22 for frontend development

## Configuration

1. Optional: `cp .env.example .env` (or `Copy-Item .env.example .env` on Windows).
2. Fill only local values in `.env`. Never commit `.env`.
3. If `.env` is absent, Compose uses development defaults documented in `deploy/compose/docker-compose.yml`.

See [secrets and configuration](../security/secrets-and-configuration.md) for which values belong locally versus GitHub Actions versus deployment.

## Start

```bash
docker compose up -d --wait
```

`compose.yaml` at the repository root includes `deploy/compose/docker-compose.yml`.

Verify with:

```bash
# Windows
.\scripts\verify-infrastructure.ps1

# Linux / macOS / Git Bash
./scripts/verify-infrastructure.sh
```

## Stop

```bash
docker compose down
```

## Service endpoints

| Service    | Host port | Notes                                      |
|------------|-----------|--------------------------------------------|
| PostgreSQL | 5432      | Database `identity`, user `identity`       |
| Redis      | 6379      | AOF enabled for development convenience    |
| RabbitMQ   | 5672      | AMQP                                       |
| RabbitMQ   | 15672     | Management UI                              |
| Seq        | 5341      | Structured logs                            |
| Prometheus | 9090      | Metrics scraping                           |
| Grafana    | 3000      | Dashboards; Prometheus datasource          |

Ports are configurable through environment variables listed in `.env.example`.

## Redis

Redis is configured with AOF (`appendonly yes`) and periodic RDB snapshots so development data survives container restarts. **Redis is not the durable source of truth for identity data.** PostgreSQL is the system of record. Use Redis later for cache, rate limits, or similar ephemeral state.

## RabbitMQ topology

Definitions in `deploy/compose/rabbitmq/definitions.json` create the messaging foundation:

| Name                     | Kind     | Purpose                                      |
|--------------------------|----------|----------------------------------------------|
| `identity.app`           | exchange | Application/command and event publish        |
| `identity.workers`       | exchange | Worker consumption                           |
| `identity.retry`         | exchange | Retry ingress                                |
| `identity.retry.wait`    | queue    | 30s TTL, then dead-letters to requeue        |
| `identity.retry.requeue` | exchange | Re-publish after the wait queue TTL          |
| `identity.dlx`           | exchange | Dead-letter ingress                          |
| `identity.dead-letter`   | queue    | Terminal failed messages                     |

Business queues are not declared yet. Application queues should bind to `identity.app` or `identity.workers` and set `x-dead-letter-exchange` to `identity.retry` or `identity.dlx` as appropriate.

## Running the API and workers on the host

With infrastructure up:

```bash
dotnet run --project src/Identity.Api/Identity.Api.csproj
dotnet run --project src/Identity.Workers/Identity.Workers.csproj
```

- API: http://localhost:5080/health
- Workers: http://localhost:5081/health
- `/health` is process liveness, not dependency readiness.
- `/metrics` is the OpenTelemetry Prometheus scrape endpoint (runtime instrumentation only).
- Development `appsettings` send Serilog output to Seq at `http://localhost:5341`.

## Frontend

```bash
cd frontend
npm ci
npm run dev
```

This scaffold has no authentication UI.

## Logs

```bash
docker compose logs -f seq
```

Seq UI: http://localhost:5341

## Image versions

Images are pinned in Compose (not `latest`):

- `postgres:18.6-alpine`
- `redis:7.4.10-alpine`
- `rabbitmq:4.2.9-management-alpine`
- `datalust/seq:2025.2.16202`
- `prom/prometheus:v3.14.0`
- `grafana/grafana:12.2.10`

## Container health versus application readiness

Compose health checks prove that the **container process** accepted probes (for example `pg_isready`). They do not mean the API is ready to serve identity traffic or that migrations have run. Application readiness probes that check PostgreSQL, Redis, and RabbitMQ will be added with the application phase.
