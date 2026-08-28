# Infrastructure architecture

This document describes the infrastructure foundation. It matches the Compose stack, observability wiring, and repository layout in this phase. Authentication and identity domain logic are not implemented.

## Runtime topology

```text
React
  |
API
  |
+---------+---------+
|         |         |
Postgres Redis   RabbitMQ
                  |
                Workers
```

```mermaid
flowchart TD
    React[React + TypeScript + Vite] --> Api[Identity.Api]
    Api --> Postgres[(PostgreSQL)]
    Api --> Redis[(Redis)]
    Api --> RabbitMQ[RabbitMQ]
    RabbitMQ --> Workers[Identity.Workers]
```

PostgreSQL is the durable source of truth for identity data (when that data exists). Redis is not. RabbitMQ carries application and worker messages; workers are not consuming business queues yet.

## Observability topology

```text
API/Workers
   |
OpenTelemetry
   |
Prometheus
   |
Grafana

API/Workers
   |
Serilog
   |
Seq
```

```mermaid
flowchart TD
    Apps[API / Workers] --> Otel[OpenTelemetry]
    Otel --> Prom[Prometheus]
    Prom --> Grafana[Grafana]
    Apps --> Serilog[Serilog]
    Serilog --> Seq[Seq]
```

- **Serilog** writes structured logs to the console and, when `Seq:ServerUrl` is set, to Seq.
- **OpenTelemetry** instruments ASP.NET Core and HttpClient. Metrics are exposed at `/metrics` for Prometheus. Traces/metrics are exported via OTLP only when `OpenTelemetry:OtlpEndpoint` is configured.
- **Prometheus** scrapes itself. API and worker scrape jobs use empty file-based discovery (`deploy/monitoring/prometheus/sd/`) until those processes run in the Compose network.
- **Grafana** is provisioned with Prometheus as the default datasource. OTP counters are exposed on `/metrics` when the API or workers run.

## Docker networks

| Network                   | Members                                              |
|---------------------------|------------------------------------------------------|
| `identity-data`           | postgres, redis, rabbitmq, seq, prometheus, mailpit |
| `identity-observability`  | seq, prometheus, grafana                             |

Seq and Prometheus sit on both networks so future API/worker containers on `identity-data` can emit logs and be scraped without joining the Grafana network.

## Compose services

| Service    | Image                              | Volume            | Health check                         |
|------------|------------------------------------|-------------------|--------------------------------------|
| postgres   | `postgres:18.6-alpine`             | `postgres-data`   | `pg_isready`                         |
| redis      | `redis:7.4.10-alpine`              | `redis-data`      | `redis-cli ping`                     |
| rabbitmq   | `rabbitmq:4.2.9-management-alpine` | `rabbitmq-data`   | `rabbitmq-diagnostics ping`          |
| seq        | `datalust/seq:2025.2.16202`        | `seq-data`        | `GET /health`                        |
| prometheus | `prom/prometheus:v3.14.0`          | `prometheus-data` | `GET /-/healthy`                     |
| grafana    | `grafana/grafana:12.2.10`          | `grafana-data`    | `GET /api/health`                    |
| mailpit    | `axllent/mailpit:v1.31.0`          | (none)            | `GET /live`                          |

Restart policy is `unless-stopped`. Ports are configurable. Credentials come from environment variables; repository defaults are local-development placeholders only.

## Application images

Multi-stage Dockerfiles in `deploy/docker/`:

| Image            | Dockerfile              | Runtime user        |
|------------------|-------------------------|---------------------|
| identity-api     | `api.Dockerfile`        | `APP_UID` (non-root)|
| identity-workers | `worker.Dockerfile`     | `APP_UID` (non-root)|
| identity-web     | `frontend.Dockerfile`   | nginx UID 101       |

Secrets are not baked into images. Seq typically initializes `/data` as root inside its official image; that is a vendor image constraint, not an application container.

## Solution structure

Clean architecture projects under `src/` and tests under `tests/`. `Identity.Infrastructure` registers observability plus the OTP persistence, Redis rate limiting, and RabbitMQ worker adapters. See [OTP architecture](otp.md).

## Health model

| Layer            | What it means                                      | What it does not mean                          |
|------------------|----------------------------------------------------|------------------------------------------------|
| Compose health   | The container accepted its probe                   | The identity API is ready                      |
| `GET /health`    | The API/worker process is running                  | PostgreSQL/Redis/RabbitMQ are reachable        |
| Readiness (later)| Dependencies required to serve traffic are up      | Business authentication is implemented         |
